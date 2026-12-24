#!/usr/bin/env python3
"""ADR-037 mechanical safety checks: protected hubs, move-only splits, bridge, hash.

Fail-closed. No third-party packages. Diffs against the pull-request base SHA so
stacked PRs are not compared with ``main``.
"""

from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
from collections.abc import Iterable, Sequence
from dataclasses import dataclass
from pathlib import Path

import pr_agent_gate as gate

PINNED_HASH = "17144800277401907079"
BRIDGE_PATH = "src/ProjectAegis.Delegation.UnityAdapter/Bridge/DelegationBridge.cs"

# Whole-file hubs. DelegationBridge is never treated as a move-only candidate.
PROTECTED_FILES = (
    BRIDGE_PATH,
    "unity/ProjectAegis/Assets/Scripts/Runtime/DelegationBridgeHost.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/DelegationBridgeHost.cs.meta",
    "src/ProjectAegis.Data/WriteGate/CatalogWriteGate.cs",
    "src/ProjectAegis.Delegation/Orchestration/SimulationSession.cs",
    "src/ProjectAegis.Data/Scenario/Authoring/ScenarioDocumentEditor.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/MapPlaceholderPanelHost.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/MapPlaceholderPanelHost.cs.meta",
    "unity/ProjectAegis/Assets/Scripts/Runtime/GlobeMapProductHost.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/GlobeMapProductHost.cs.meta",
    "src/ProjectAegis.Delegation/Input/C2CommandIssuance.cs",
    "src/ProjectAegis.Delegation.UnityAdapter/Bridge/C2PlayerCommandBridge.cs",
    "src/ProjectAegis.Delegation/Projection/DatalinkPictureProjection.cs",
    "src/ProjectAegis.Delegation/Projection/TacticalOverlayProjection.cs",
)

PROTECTED_PREFIXES = (
    "src/ProjectAegis.Delegation/Orchestration/SimulationSession",
    "src/ProjectAegis.Data/WriteGate/CatalogWriteGate",
    "src/ProjectAegis.Data/Scenario/Authoring/ScenarioDocumentEditor",
)

GOLDEN_PREFIX = "tests/regression/replay-golden-"


@dataclass(frozen=True)
class CheckResult:
    ok: bool
    message: str


def is_golden(path: str) -> bool:
    name = path.replace("\\", "/")
    return name.startswith(GOLDEN_PREFIX)


def is_bridge(path: str) -> bool:
    return path.replace("\\", "/") == BRIDGE_PATH


def is_protected(path: str) -> bool:
    name = path.replace("\\", "/")
    if name in PROTECTED_FILES or is_golden(name):
        return True
    return any(name.startswith(prefix) and name.endswith(".cs") for prefix in PROTECTED_PREFIXES)


def git(repo: Path, *args: str, check: bool = True) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        ["git", *args],
        cwd=repo,
        check=check,
        capture_output=True,
        text=True,
    )


def resolve_sha(repo: Path, ref: str) -> str | None:
    result = git(repo, "rev-parse", "--verify", f"{ref}^{{commit}}", check=False)
    if result.returncode != 0:
        return None
    return result.stdout.strip()


def changed_paths(repo: Path, base: str, head: str) -> list[str]:
    base_sha = resolve_sha(repo, base)
    head_sha = resolve_sha(repo, head)
    if base_sha is None or head_sha is None:
        raise ValueError(f"unable to resolve diff range {base}...{head}")
    result = git(repo, "diff", "--name-only", "--find-renames", f"{base_sha}...{head_sha}")
    return [line.strip() for line in result.stdout.splitlines() if line.strip()]


def name_status(repo: Path, base: str, head: str) -> list[tuple[str, str, str | None]]:
    result = git(repo, "diff", "--name-status", "--find-renames", f"{base}...{head}")
    rows: list[tuple[str, str, str | None]] = []
    for line in result.stdout.splitlines():
        parts = line.split("\t")
        if len(parts) == 2:
            rows.append((parts[0], parts[1], None))
        elif len(parts) >= 3:
            rows.append((parts[0], parts[2], parts[1]))
    return rows


def _is_split_boilerplate(line: str) -> bool:
    """Ignore wrappers that ADR-033 partial-class splits must add."""
    stripped = line.strip()
    if not stripped or stripped in {"{", "}"}:
        return True
    if stripped.startswith(("using ", "namespace ", "#")):
        return True
    lowered = stripped.rstrip("{").strip()
    return lowered.endswith("class SimulationSession") or lowered.endswith(
        "class CatalogWriteGate"
    ) or lowered.endswith("class ScenarioDocumentEditor") or lowered.startswith(
        ("public sealed class ", "public partial class ", "sealed class ", "partial class ", "class ")
    )


def _file_text(repo: Path, sha: str, path: str) -> str | None:
    result = git(repo, "show", f"{sha}:{path}", check=False)
    if result.returncode != 0:
        return None
    return result.stdout


def _significant_seq(text: str | None) -> list[str]:
    if text is None:
        return []
    return [line for line in text.splitlines() if not _is_split_boilerplate(line)]


def _is_subsequence(needle: Sequence[str], haystack: Sequence[str]) -> bool:
    index = 0
    for item in haystack:
        if index < len(needle) and needle[index] == item:
            index += 1
    return index == len(needle)


def _removed_runs(base_seq: Sequence[str], head_seq: Sequence[str]) -> list[list[str]] | None:
    """Return contiguous removed runs if ``head_seq`` keeps remaining lines in order."""
    if not _is_subsequence(head_seq, base_seq):
        return None
    runs: list[list[str]] = []
    current: list[str] = []
    head_index = 0
    for line in base_seq:
        if head_index < len(head_seq) and head_seq[head_index] == line:
            if current:
                runs.append(current)
                current = []
            head_index += 1
        else:
            current.append(line)
    if current:
        runs.append(current)
    return runs


def _contains_contiguous(haystack: Sequence[str], block: Sequence[str]) -> bool:
    size = len(block)
    if size == 0:
        return True
    for start in range(len(haystack) - size + 1):
        if list(haystack[start : start + size]) == list(block):
            return True
    return False


def _consume_ordered_runs(dest_seq: Sequence[str], runs: Sequence[Sequence[str]]) -> list[list[str]] | None:
    """Consume destination lines as source-ordered contiguous moved blocks."""
    remaining = [list(run) for run in runs]
    cursor = 0
    used: list[list[str]] = []
    while cursor < len(dest_seq):
        matched = False
        for index, run in enumerate(remaining):
            size = len(run)
            if size and list(dest_seq[cursor : cursor + size]) == run:
                used.append(run)
                del remaining[index]
                cursor += size
                matched = True
                break
        if not matched:
            return None
    return used


def _family_paths(changed: Iterable[str], statuses: Sequence[tuple[str, str, str | None]]) -> list[str]:
    family: set[str] = set()
    for path in changed:
        if is_protected(path) and not is_bridge(path) and not is_golden(path):
            family.add(path)
    for status, path, previous in statuses:
        if status.startswith("R") and previous and is_protected(previous) and not is_bridge(previous):
            family.add(path)
            family.add(previous)
    return sorted(family)


def is_move_only(repo: Path, base: str, head: str, changed: Sequence[str]) -> bool:
    protected = [path for path in changed if is_protected(path)]
    if not protected:
        return True
    if any(is_bridge(path) or is_golden(path) for path in protected):
        return False
    statuses = name_status(repo, base, head)
    protected_statuses = [
        (status, path, previous)
        for status, path, previous in statuses
        if is_protected(path) or (previous and is_protected(previous))
    ]
    if protected_statuses and all(
        status.startswith("R") and status[1:] == "100" for status, _path, _previous in protected_statuses
    ):
        return True
    family = set(_family_paths(changed, statuses))
    for _status, path, previous in statuses:
        for candidate in (path, previous):
            if candidate and is_protected(candidate) and not is_bridge(candidate) and not is_golden(candidate):
                family.add(candidate)
    family_paths = sorted(family)
    if not family_paths:
        return False
    base_sha = resolve_sha(repo, base)
    head_sha = resolve_sha(repo, head)
    if base_sha is None or head_sha is None:
        return False

    removed_runs: list[list[str]] = []
    dest_sequences: list[list[str]] = []
    base_lines: list[str] = []
    head_lines: list[str] = []
    for path in family_paths:
        base_seq = _significant_seq(_file_text(repo, base_sha, path))
        head_seq = _significant_seq(_file_text(repo, head_sha, path))
        base_lines.extend(base_seq)
        head_lines.extend(head_seq)
        if base_seq:
            runs = _removed_runs(base_seq, head_seq)
            if runs is None:
                return False
            removed_runs.extend(runs)
            leftover = [line for line in head_seq if line not in base_seq]
            if leftover:
                return False
        elif head_seq:
            dest_sequences.append(head_seq)
    if sorted(base_lines) != sorted(head_lines):
        return False
    if not removed_runs:
        return False
    unused = [list(run) for run in removed_runs]
    for dest in dest_sequences:
        consumed = _consume_ordered_runs(dest, unused)
        if consumed is None:
            return False
        for run in consumed:
            unused.remove(run)
            if not _contains_contiguous(dest, run):
                return False
    return not unused


def evaluate_hash(repo: Path) -> CheckResult:
    golden_dir = repo / "tests" / "regression"
    if not golden_dir.is_dir():
        return CheckResult(False, f"Hash check failed: {golden_dir} is missing.")
    found = False
    for path in golden_dir.rglob("*"):
        if not path.is_file():
            continue
        try:
            text = path.read_text(encoding="utf-8", errors="replace")
        except OSError as exc:
            return CheckResult(False, f"Hash check failed: cannot read {path}: {exc}")
        if PINNED_HASH in text:
            found = True
            break
    if not found:
        return CheckResult(
            False,
            f"Hash check failed: pinned Baltic hash {PINNED_HASH} is missing from tests/regression.",
        )
    return CheckResult(True, f"Hash check passed: {PINNED_HASH} is present.")


def evaluate_bridge(repo: Path, base: str, head: str, owner_signoff: bool) -> CheckResult:
    try:
        changed = changed_paths(repo, base, head)
    except ValueError as exc:
        return CheckResult(False, f"DelegationBridge hotpath check failed closed: {exc}")
    if BRIDGE_PATH not in changed and not any(is_bridge(path) for path in changed):
        # Also catch rename-away of the bridge file.
        statuses = name_status(repo, resolve_sha(repo, base) or base, resolve_sha(repo, head) or head)
        renamed_away = any(previous == BRIDGE_PATH for _status, _path, previous in statuses)
        if not renamed_away:
            return CheckResult(True, "DelegationBridge hotpath check passed: file unchanged.")
    if owner_signoff:
        return CheckResult(True, "DelegationBridge.cs changed with owner-signoff.")
    tick_note = ""
    base_sha = resolve_sha(repo, base)
    head_sha = resolve_sha(repo, head)
    if base_sha and head_sha:
        diff = git(repo, "diff", f"{base_sha}...{head_sha}", "--", BRIDGE_PATH, check=False).stdout
        if "Tick" in diff:
            tick_note = " Tick/hotpath region is in the diff."
    return CheckResult(
        False,
        "DelegationBridge hotpath check failed: unauthorized diff to "
        f"{BRIDGE_PATH}.{tick_note} Owner sign-off is required.",
    )


def evaluate_protected(repo: Path, base: str, head: str, owner_signoff: bool) -> CheckResult:
    try:
        changed = changed_paths(repo, base, head)
    except ValueError as exc:
        return CheckResult(False, f"Protected-file check failed closed: {exc}")
    hits = [path for path in changed if is_protected(path)]
    statuses = name_status(repo, resolve_sha(repo, base) or base, resolve_sha(repo, head) or head)
    for status, path, previous in statuses:
        if previous and is_protected(previous) and previous not in hits:
            hits.append(previous)
        if is_protected(path) and path not in hits:
            hits.append(path)
    if not hits:
        return CheckResult(True, "Protected-file check passed: no protected hub or golden file changed.")
    if owner_signoff:
        return CheckResult(
            True,
            "Protected-file check passed with owner-signoff for: " + ", ".join(hits),
        )
    if is_move_only(repo, resolve_sha(repo, base) or base, resolve_sha(repo, head) or head, hits):
        return CheckResult(
            True,
            "Protected-file check passed: ADR-033 move-only / pure-split verified for: " + ", ".join(hits),
        )
    return CheckResult(
        False,
        "Protected-file check failed closed. Non-move edits touch protected hubs without owner-signoff: "
        + ", ".join(hits),
    )


def resolve_range(repo: Path, base: str | None, head: str | None) -> tuple[str, str]:
    head_ref = head or os.environ.get("GITHUB_SHA") or "HEAD"
    if base:
        return base, head_ref
    for key in ("MECHANICAL_SAFETY_BASE", "GITHUB_BASE_SHA"):
        value = os.environ.get(key)
        if value:
            return value, head_ref
    base_branch = os.environ.get("GITHUB_BASE_REF") or os.environ.get("BUILDKITE_PULL_REQUEST_BASE_BRANCH")
    if base_branch:
        remote_ref = f"origin/{base_branch}"
        if resolve_sha(repo, remote_ref) is None:
            git(repo, "fetch", "--no-tags", "origin", base_branch, check=False)
        merge = git(repo, "merge-base", head_ref, remote_ref, check=False)
        if merge.returncode == 0 and merge.stdout.strip():
            return merge.stdout.strip(), head_ref
        if resolve_sha(repo, remote_ref):
            return remote_ref, head_ref
    before = os.environ.get("GITHUB_EVENT_BEFORE") or os.environ.get("BUILDKITE_COMMIT")
    if os.environ.get("GITHUB_EVENT_NAME") == "push" and os.environ.get("GITHUB_EVENT_BEFORE"):
        return os.environ["GITHUB_EVENT_BEFORE"], head_ref
    parent = git(repo, "rev-parse", "--verify", f"{head_ref}^", check=False)
    if parent.returncode == 0:
        return parent.stdout.strip(), head_ref
    raise ValueError("no diff base could be resolved")


def github_token() -> str:
    return os.environ.get("GITHUB_TOKEN") or os.environ.get("GH_TOKEN") or ""


def github_repository() -> str:
    repo = os.environ.get("GITHUB_REPOSITORY", "").strip()
    if repo:
        return repo
    url = os.environ.get("BUILDKITE_REPO", "").strip()
    if url.endswith(".git"):
        url = url[: -len(".git")]
    if "github.com:" in url:
        return url.split("github.com:", 1)[1]
    if "github.com/" in url:
        return url.split("github.com/", 1)[1]
    return ""


def resolve_pr_number() -> int | None:
    event_path = os.environ.get("GITHUB_EVENT_PATH")
    if event_path:
        try:
            with open(event_path, encoding="utf-8") as handle:
                event = json.load(handle)
            pull = event.get("pull_request") if isinstance(event, dict) else None
            number = pull.get("number") if isinstance(pull, dict) else None
            if isinstance(number, int):
                return number
        except (OSError, ValueError):
            return None
    for key in ("BUILDKITE_PULL_REQUEST", "GITHUB_PR_NUMBER", "PR_NUMBER"):
        value = os.environ.get(key, "").strip()
        if value.isdigit():
            return int(value)
    return None


def is_pr_context() -> bool:
    if os.environ.get("GITHUB_EVENT_NAME") == "pull_request":
        return True
    pull = os.environ.get("BUILDKITE_PULL_REQUEST", "").strip()
    return pull.isdigit()


def approval_checks_required() -> bool:
    """PR approval can be verified only in pull-request contexts."""
    return is_pr_context()


def owner_signoff_from_env() -> bool:
    flag = os.environ.get("MECHANICAL_SAFETY_OWNER_SIGNOFF", "").strip().lower()
    if flag in {"1", "true", "yes"}:
        return True
    if not approval_checks_required():
        return False
    number = resolve_pr_number()
    token = github_token()
    repo_name = github_repository()
    if number is None or not token or not repo_name:
        return False
    try:
        return gate.GitHubApi(repo_name, token).owner_signoff(number)
    except (OSError, ValueError, gate.ApiError, gate.RateLimited):
        return False


def emit(result: CheckResult, title: str) -> int:
    text = result.message.strip()
    if result.ok:
        print(text)
        return 0
    print(f"::error title={title}::{text}")
    print(text, file=sys.stderr)
    return 1


def main(argv: Sequence[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="ADR-037 mechanical safety checks")
    parser.add_argument("command", choices=("protected", "bridge", "hash", "all"))
    parser.add_argument("--repo", default=".")
    parser.add_argument("--base")
    parser.add_argument("--head")
    parser.add_argument("--owner-signoff", action="store_true")
    args = parser.parse_args(list(sys.argv[1:] if argv is None else argv[1:]))
    repo = Path(args.repo).resolve()
    signoff = bool(args.owner_signoff) or owner_signoff_from_env()
    if args.command == "hash":
        return emit(evaluate_hash(repo), "Hash")
    try:
        base, head = resolve_range(repo, args.base, args.head)
    except ValueError as exc:
        return emit(CheckResult(False, f"Mechanical safety check failed closed: {exc}"), "Mechanical safety")
    commands = ("protected", "bridge", "hash") if args.command == "all" else (args.command,)
    status = 0
    for command in commands:
        if command in {"protected", "bridge"} and not approval_checks_required():
            result = CheckResult(
                True,
                f"{command} check skipped outside a pull-request context; "
                "approval-dependent hub checks run on PRs only.",
            )
            title = "Protected files and move-only" if command == "protected" else "DelegationBridge hotpath"
        elif command == "protected":
            result = evaluate_protected(repo, base, head, signoff)
            title = "Protected files and move-only"
        elif command == "bridge":
            result = evaluate_bridge(repo, base, head, signoff)
            title = "DelegationBridge hotpath"
        else:
            result = evaluate_hash(repo)
            title = "Hash"
        status = emit(result, title) or status
        if status != 0 and args.command != "all":
            return status
    return status


if __name__ == "__main__":
    raise SystemExit(main())
