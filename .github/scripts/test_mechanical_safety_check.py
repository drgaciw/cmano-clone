"""Unit tests for ADR-037 mechanical safety checks."""

from __future__ import annotations

import json
import os
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import mechanical_safety_check as safety

BRIDGE = "src/ProjectAegis.Delegation.UnityAdapter/Bridge/DelegationBridge.cs"
SESSION = "src/ProjectAegis.Delegation/Orchestration/SimulationSession.cs"
SESSION_WATCH = "src/ProjectAegis.Delegation/Orchestration/SimulationSession.Watch.cs"
WRITE_GATE = "src/ProjectAegis.Data/WriteGate/CatalogWriteGate.cs"
EDITOR = "src/ProjectAegis.Data/Scenario/Authoring/ScenarioDocumentEditor.cs"
GOLDEN = "tests/regression/replay-golden-baltic.txt"
HASH = "17144800277401907079"


def _git(repo: Path, *args: str) -> str:
    result = subprocess.run(
        ["git", *args],
        cwd=repo,
        check=True,
        capture_output=True,
        text=True,
    )
    return result.stdout


def _write(repo: Path, relative: str, content: str) -> None:
    path = repo / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")


class MechanicalSafetyRepoTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.repo = Path(self._tmp.name)
        _git(self.repo, "init")
        _git(self.repo, "config", "user.email", "safety@example.test")
        _git(self.repo, "config", "user.name", "Safety Test")
        _write(
            self.repo,
            BRIDGE,
            "class DelegationBridge {\n  public void Tick() { /* hotpath */ }\n}\n",
        )
        _write(
            self.repo,
            SESSION,
            "class SimulationSession {\n  void Watch() {}\n  void Tick() {}\n}\n",
        )
        _write(
            self.repo,
            WRITE_GATE,
            "class CatalogWriteGate {\n  void Open() { _connection.Open(); }\n  void Schema() { EnsureSchema(); }\n}\n",
        )
        _write(self.repo, EDITOR, "class ScenarioDocumentEditor {\n  void Save() {}\n}\n")
        _write(self.repo, GOLDEN, f"hash {HASH}\n")
        _write(self.repo, "README.md", "base\n")
        _git(self.repo, "add", ".")
        _git(self.repo, "commit", "-m", "base")
        self.base = _git(self.repo, "rev-parse", "HEAD").strip()

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _commit(self, message: str) -> str:
        _git(self.repo, "add", "-A")
        _git(self.repo, "commit", "-m", message)
        return _git(self.repo, "rev-parse", "HEAD").strip()

    def test_unrelated_edit_passes(self) -> None:
        _write(self.repo, "README.md", "changed\n")
        head = self._commit("docs")
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertTrue(result.ok, result.message)
        bridge = safety.evaluate_bridge(self.repo, self.base, head, owner_signoff=False)
        self.assertTrue(bridge.ok, bridge.message)

    def test_delegation_bridge_edit_fails_closed(self) -> None:
        _write(
            self.repo,
            BRIDGE,
            "class DelegationBridge {\n  public void Tick() { /* edited */ }\n}\n",
        )
        head = self._commit("bridge")
        protected = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(protected.ok)
        self.assertIn("DelegationBridge.cs", protected.message)
        bridge = safety.evaluate_bridge(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(bridge.ok)
        self.assertIn("Tick", bridge.message)

    def test_owner_signoff_waives_protected_hub_edit(self) -> None:
        _write(self.repo, WRITE_GATE, "class CatalogWriteGate {\n  void Propose() { }\n  void Approve() {}\n}\n")
        head = self._commit("write-gate")
        denied = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(denied.ok)
        allowed = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=True)
        self.assertTrue(allowed.ok, allowed.message)

    def test_move_only_split_of_simulation_session_passes(self) -> None:
        _write(self.repo, SESSION, "class SimulationSession {\n  void Tick() {}\n}\n")
        _write(self.repo, SESSION_WATCH, "class SimulationSession {\n  void Watch() {}\n}\n")
        head = self._commit("split")
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertTrue(result.ok, result.message)
        self.assertIn("move-only", result.message.lower())

    def test_split_with_behavioral_edit_fails_closed(self) -> None:
        _write(self.repo, SESSION, "class SimulationSession {\n  void Tick() { changed(); }\n}\n")
        _write(self.repo, SESSION_WATCH, "class SimulationSession {\n  void Watch() {}\n}\n")
        head = self._commit("split-edit")
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(result.ok)
        self.assertIn("SimulationSession", result.message)

    def test_pure_rename_of_protected_hub_passes(self) -> None:
        source = self.repo / EDITOR
        dest = self.repo / "src/ProjectAegis.Data/Scenario/Authoring/ScenarioDocumentEditor.Moved.cs"
        dest.write_text(source.read_text(encoding="utf-8"), encoding="utf-8")
        source.unlink()
        head = self._commit("rename")
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertTrue(result.ok, result.message)

    def test_replay_golden_edit_fails_without_signoff(self) -> None:
        _write(self.repo, GOLDEN, f"hash {HASH}\nrebless\n")
        head = self._commit("golden")
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(result.ok)
        self.assertIn("replay-golden", result.message)

    def test_hash_present_passes_and_missing_fails(self) -> None:
        present = safety.evaluate_hash(self.repo)
        self.assertTrue(present.ok, present.message)
        (self.repo / GOLDEN).write_text("no hash here\n", encoding="utf-8")
        missing = safety.evaluate_hash(self.repo)
        self.assertFalse(missing.ok)
        self.assertIn(HASH, missing.message)

    def test_stacked_diff_uses_parent_base_not_main(self) -> None:
        _write(self.repo, "README.md", "parent\n")
        parent = self._commit("parent")
        _git(self.repo, "checkout", "-b", "child")
        _write(self.repo, "child.txt", "only child\n")
        child = self._commit("child")
        vs_parent = safety.changed_paths(self.repo, parent, child)
        vs_main = safety.changed_paths(self.repo, self.base, child)
        self.assertEqual(vs_parent, ["child.txt"])
        self.assertIn("README.md", vs_main)
        result = safety.evaluate_protected(self.repo, parent, child, owner_signoff=False)
        self.assertTrue(result.ok, result.message)

    def test_missing_base_fails_closed(self) -> None:
        result = safety.evaluate_protected(self.repo, "deadbeef", "HEAD", owner_signoff=False)
        self.assertFalse(result.ok)

    def test_in_file_statement_swap_is_not_move_only(self) -> None:
        _write(
            self.repo,
            WRITE_GATE,
            "class CatalogWriteGate {\n  void Schema() { EnsureSchema(); }\n  void Open() { _connection.Open(); }\n}\n",
        )
        head = self._commit("reorder")
        self.assertFalse(safety.is_move_only(self.repo, self.base, head, [WRITE_GATE]))
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertFalse(result.ok)
        self.assertIn("CatalogWriteGate", result.message)

    def test_ordered_member_split_to_new_file_passes(self) -> None:
        _write(
            self.repo,
            WRITE_GATE,
            "class CatalogWriteGate {\n  void Schema() { EnsureSchema(); }\n}\n",
        )
        _write(
            self.repo,
            "src/ProjectAegis.Data/WriteGate/CatalogWriteGate.Open.cs",
            "class CatalogWriteGate {\n  void Open() { _connection.Open(); }\n}\n",
        )
        head = self._commit("ordered-split")
        changed = safety.changed_paths(self.repo, self.base, head)
        self.assertTrue(safety.is_move_only(self.repo, self.base, head, changed))
        result = safety.evaluate_protected(self.repo, self.base, head, owner_signoff=False)
        self.assertTrue(result.ok, result.message)


class OwnerSignoffContextTests(unittest.TestCase):
    def setUp(self) -> None:
        # Clear the process environment for each test so GitHub Actions /
        # Buildkite runner vars cannot leak in. Restore the original mapping
        # afterwards so this class cannot leak an empty env to later tests.
        patcher = mock.patch.dict(os.environ, {}, clear=True)
        patcher.start()
        self.addCleanup(patcher.stop)

    def test_ambient_github_event_does_not_override_buildkite_pr(self) -> None:
        # Runner GITHUB_EVENT_PATH / GITHUB_EVENT_NAME must not leak into this
        # class: resolve_pr_number() prefers the event payload over Buildkite.
        self.assertNotIn("GITHUB_EVENT_PATH", os.environ)
        self.assertNotIn("GITHUB_EVENT_NAME", os.environ)
        os.environ["BUILDKITE_PULL_REQUEST"] = "948"
        os.environ["BUILDKITE_REPO"] = "git@github.com:drgaciw/cmano-clone.git"
        os.environ["GITHUB_TOKEN"] = "token"
        with mock.patch.object(safety.gate.GitHubApi, "owner_signoff", return_value=True) as signoff:
            self.assertTrue(safety.owner_signoff_from_env())
            signoff.assert_called_once_with(948)

    def test_buildkite_pr_reads_signoff_when_token_available(self) -> None:
        os.environ["BUILDKITE_PULL_REQUEST"] = "948"
        os.environ["BUILDKITE_REPO"] = "git@github.com:drgaciw/cmano-clone.git"
        os.environ["GITHUB_TOKEN"] = "token"
        with mock.patch.object(safety.gate.GitHubApi, "owner_signoff", return_value=True) as signoff:
            self.assertTrue(safety.owner_signoff_from_env())
            signoff.assert_called_once_with(948)

    def test_github_push_to_main_does_not_require_pr_signoff(self) -> None:
        os.environ["GITHUB_EVENT_NAME"] = "push"
        self.assertFalse(safety.is_pr_context())
        self.assertFalse(safety.owner_signoff_from_env())
        self.assertFalse(safety.approval_checks_required())

    def test_pr_without_owner_signoff_stays_fail_closed(self) -> None:
        os.environ["GITHUB_EVENT_NAME"] = "pull_request"
        os.environ["GITHUB_TOKEN"] = "token"
        os.environ["GITHUB_REPOSITORY"] = "drgaciw/cmano-clone"
        with tempfile.NamedTemporaryFile("w", encoding="utf-8", delete=False) as handle:
            json.dump({"pull_request": {"number": 12}}, handle)
            event_path = handle.name
        os.environ["GITHUB_EVENT_PATH"] = event_path
        try:
            with mock.patch.object(safety.gate.GitHubApi, "owner_signoff", return_value=False):
                self.assertTrue(safety.is_pr_context())
                self.assertTrue(safety.approval_checks_required())
                self.assertFalse(safety.owner_signoff_from_env())
        finally:
            os.unlink(event_path)


class WorkflowContractTests(unittest.TestCase):
    def test_mechanical_safety_workflow_is_fail_closed_and_unprivileged(self) -> None:
        workflow = Path(__file__).resolve().parents[1] / "workflows" / "mechanical-safety.yml"
        text = workflow.read_text(encoding="utf-8")
        self.assertIn("pull_request:", text)
        self.assertNotIn("pull_request_target", text)
        self.assertNotIn("workflow_dispatch", text)
        self.assertIn("ubuntu-latest", text)
        self.assertIn("contents: read", text)
        self.assertIn("Protected files and move-only", text)
        self.assertIn("DelegationBridge hotpath", text)
        self.assertIn("mechanical_safety_check.py", text)
        self.assertNotIn("|| true", text)

    def test_soak_workflow_keeps_buildkite_and_uses_global_json(self) -> None:
        workflow = Path(__file__).resolve().parents[1] / "workflows" / "adr-031-gha-soak.yml"
        text = workflow.read_text(encoding="utf-8")
        self.assertIn("schedule:", text)
        self.assertIn("global-json-file: global.json", text)
        self.assertIn("tools/buildkite/baltic-replay.sh", text)
        self.assertIn("tools/buildkite/agent-gitleaks.sh", text)
        self.assertNotIn("workflow_dispatch", text)
        self.assertNotIn("pull_request_target", text)
        self.assertIn("Buildkite stays required", text)


if __name__ == "__main__":
    unittest.main()
