"""Unit tests for the pull-request agent gate matcher and glob overlap."""

from __future__ import annotations

import email.utils
import io
import json
import os
import tempfile
import unittest
import urllib.request
from contextlib import redirect_stdout
from pathlib import Path

import pr_agent_gate as gate

REPO_ROOT = Path(__file__).resolve().parents[2]

HOST_CS = "unity/ProjectAegis/Assets/Scripts/Runtime/DelegationBridgeHost.cs"
HOST_META = "unity/ProjectAegis/Assets/Scripts/Runtime/DelegationBridgeHost.cs.meta"

HARD_NO = (
    "src/ProjectAegis.Delegation.UnityAdapter/Bridge/DelegationBridge.cs",
    HOST_CS,
    HOST_META,
    "src/ProjectAegis.Data/WriteGate/CatalogWriteGate.cs",
    "src/ProjectAegis.Delegation/Orchestration/SimulationSession.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/MapPlaceholderPanelHost.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/MapPlaceholderPanelHost.cs.meta",
    "unity/ProjectAegis/Assets/Scripts/Runtime/GlobeMapProductHost.cs",
    "unity/ProjectAegis/Assets/Scripts/Runtime/GlobeMapProductHost.cs.meta",
    "src/ProjectAegis.Delegation/Input/C2CommandIssuance.cs",
    "src/ProjectAegis.Delegation.UnityAdapter/Bridge/C2PlayerCommandBridge.cs",
    "src/ProjectAegis.Delegation/Projection/DatalinkPictureProjection.cs",
    "src/ProjectAegis.Delegation/Projection/TacticalOverlayProjection.cs",
    "tests/regression/replay-golden-*",
)

TEMPLATE = ".github/pull_request_template.md"


class DrgIdTests(unittest.TestCase):
    def test_matches_title_branch_or_body_case_insensitively(self) -> None:
        self.assertTrue(gate.has_drg_id("DRG-776: add gate", "feature", ""))
        self.assertTrue(gate.has_drg_id("add gate", "cursor/drg-776-pr-agent-gate", ""))
        self.assertTrue(gate.has_drg_id("add gate", "feature", "Closes drg-12\n"))
        self.assertTrue(gate.has_drg_id("Prefix DRG-1 suffix", "feature", ""))

    def test_cma_id_on_its_own_does_not_count(self) -> None:
        self.assertFalse(gate.has_drg_id("CMA-13 fix", "fix/cma-13-jsonl", "Closes CMA-13"))

    def test_rejects_missing_digits_and_embedded_word(self) -> None:
        self.assertFalse(gate.has_drg_id("DRG-", "feature", "DRG- next"))
        self.assertFalse(gate.has_drg_id("XDRG-12", "preDRG-3-branch", "notDRG-9"))

    def test_owner_is_not_skipped_and_still_needs_a_drg_id(self) -> None:
        self.assertFalse(gate.is_skipped_author("drgaciw"))
        result = gate.evaluate_drg_id("docs only", "docs/readme", "", "drgaciw")
        self.assertFalse(result.ok)
        self.assertIn("DRG-", result.message)

    def test_renovate_and_dependabot_skip_both_checks(self) -> None:
        for login in ("renovate[bot]", "dependabot[bot]", "Renovate", "Dependabot"):
            self.assertTrue(gate.is_skipped_author(login), login)
            drg = gate.evaluate_drg_id("chore(deps): bump", "renovate/hono", "", login)
            surface = gate.evaluate_surface(
                number=1,
                body="",
                author=login,
                files=["src/anywhere.cs"],
                list_open_pulls=lambda: (_ for _ in ()).throw(AssertionError("API used")),
                list_files=lambda _number: (_ for _ in ()).throw(AssertionError("API used")),
            )
            self.assertTrue(drg.ok and drg.skipped, login)
            self.assertTrue(surface.ok and surface.skipped, login)


class SurfaceParseTests(unittest.TestCase):
    def test_parses_template_line_after_closes(self) -> None:
        body = (
            "Closes DRG-776\n"
            "Surface: .github/workflows/pr-agent-gate.yml, "
            "`.github/scripts/pr_agent_gate.py`, "
            ".github/scripts/test_pr_agent_gate.py\n"
        )
        self.assertEqual(
            gate.parse_surface(body),
            [
                ".github/workflows/pr-agent-gate.yml",
                ".github/scripts/pr_agent_gate.py",
                ".github/scripts/test_pr_agent_gate.py",
            ],
        )

    def test_accepts_list_marker_and_whitespace_separated_paths(self) -> None:
        body = "- Surface: src/Foo.cs src/Bar.cs\n"
        self.assertEqual(gate.parse_surface(body), ["src/Foo.cs", "src/Bar.cs"])

    def test_ignores_a_mention_that_is_not_the_surface_line(self) -> None:
        body = "See Surface: not-a-declaration\nSurface: real/path.cs\n"
        self.assertEqual(gate.parse_surface(body), ["real/path.cs"])

    def test_missing_line_is_none_and_blank_line_is_empty(self) -> None:
        self.assertIsNone(gate.parse_surface("Closes DRG-1\n\nNo surface here.\n"))
        self.assertIsNone(gate.parse_surface(None))
        self.assertEqual(gate.parse_surface("Surface:\n"), [])

    def test_drg_pr_without_surface_fails_and_points_at_the_template(self) -> None:
        result = gate.evaluate_surface(
            number=10,
            body="Closes DRG-10\n",
            author="someone",
            files=[".github/workflows/pr-agent-gate.yml"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertFalse(result.ok)
        self.assertIn(TEMPLATE, result.message)
        self.assertIn("Surface:", result.message)

    def test_wildcard_surface_entries_fail_closed(self) -> None:
        for entry in ("Cli.Tests/*", "*", "src/Foo?.cs", "src/[A-Z]at.cs", "src/**/*.cs", "src/Foo/"):
            result = gate.evaluate_surface(
                number=70,
                body=f"Closes DRG-70\nSurface: {entry}\n",
                author="someone",
                files=["src/Foo.cs"],
                list_open_pulls=lambda: [],
                list_files=lambda _number: [],
            )
            self.assertFalse(result.ok, entry)
            self.assertIn(entry, result.message)
            self.assertIn("exact file paths", result.message.lower())

    def test_exact_file_path_surface_is_accepted(self) -> None:
        result = gate.evaluate_surface(
            number=71,
            body="Closes DRG-71\nSurface: src/Foo.cs, src/Bar.cs\n",
            author="someone",
            files=["src/Foo.cs", "src/Bar.cs"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertTrue(result.ok, result.message)
        self.assertEqual(gate.wildcard_surface_entries(["src/Foo.cs", "src/Bar.cs"]), [])


class OwnerSignoffTests(unittest.TestCase):
    BODY = "Closes DRG-1\nSurface: " + HOST_CS + "\n"

    @staticmethod
    def _event(kind: str, login: str) -> dict[str, object]:
        return {"event": kind, "actor": {"login": login}, "label": {"name": "owner-signoff"}}

    def _run(self, signoff: object) -> gate.CheckResult:
        return gate.evaluate_surface(
            number=1,
            body=self.BODY,
            author="someone",
            files=[HOST_CS],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
            owner_signoff=signoff,  # type: ignore[arg-type]
        )

    def test_hard_no_fails_without_signoff_and_passes_with_it(self) -> None:
        self.assertFalse(self._run(None).ok)
        self.assertFalse(self._run(lambda: False).ok)
        self.assertTrue(self._run(lambda: True).ok)

    def test_signoff_does_not_waive_overlap_with_another_pull_request(self) -> None:
        result = gate.evaluate_surface(
            number=1,
            body=self.BODY,
            author="someone",
            files=[HOST_CS],
            list_open_pulls=lambda: [{"number": 2, "title": "other", "body": "Surface: " + HOST_CS}],
            list_files=lambda _number: [],
            owner_signoff=lambda: True,
        )
        self.assertFalse(result.ok)

    def test_only_an_owner_label_counts_and_unlabel_revokes_it(self) -> None:
        self.assertTrue(gate.owner_signoff_from_events([self._event("labeled", "drgaciw")]))
        self.assertFalse(gate.owner_signoff_from_events([self._event("labeled", "intruder")]))
        self.assertFalse(
            gate.owner_signoff_from_events(
                [self._event("labeled", "drgaciw"), self._event("unlabeled", "drgaciw")]
            )
        )


class GlobOverlapTests(unittest.TestCase):
    def test_literal_paths_overlap_only_when_equal(self) -> None:
        self.assertTrue(gate.paths_overlap("src/Foo.cs", "src/Foo.cs"))
        self.assertTrue(gate.paths_overlap("./src/Foo.cs", "src\\Foo.cs"))
        self.assertFalse(gate.paths_overlap("src/Foo.cs", "src/Foo.cs.meta"))
        self.assertFalse(gate.paths_overlap("src/Foo", "src/FooBar/Bar.cs"))

    def test_star_does_not_cross_directories(self) -> None:
        self.assertTrue(gate.paths_overlap("src/*.cs", "src/Foo.cs"))
        self.assertFalse(gate.paths_overlap("src/*.cs", "src/Nested/Foo.cs"))
        self.assertTrue(gate.paths_overlap("src/**/*.cs", "src/Nested/Foo.cs"))
        self.assertFalse(gate.paths_overlap("src/Foo*.cs", "src/Bar*.cs"))
        self.assertTrue(gate.paths_overlap("src/Foo*.cs", "src/FooBar.cs"))
        self.assertFalse(gate.paths_overlap("*.cs", "*.md"))
        self.assertTrue(gate.paths_overlap("*.cs", "*.cs"))

    def test_directory_prefix_and_double_star(self) -> None:
        self.assertTrue(gate.paths_overlap("src/Foo/", "src/Foo/Bar.cs"))
        self.assertFalse(gate.paths_overlap("src/Foo/", "src/FooBar/Bar.cs"))
        self.assertTrue(gate.paths_overlap("**", "src/Foo.cs"))
        self.assertFalse(gate.paths_overlap("src/**", "other/Foo.cs"))

    def test_question_mark_and_replay_golden_glob(self) -> None:
        self.assertTrue(gate.paths_overlap("src/A?.cs", "src/Ab.cs"))
        self.assertFalse(gate.paths_overlap("src/A?.cs", "src/Abc.cs"))
        golden = "tests/regression/replay-golden-baltic-engage-2026-06-02.txt"
        self.assertTrue(gate.paths_overlap("tests/regression/replay-golden-*", golden))
        self.assertFalse(gate.paths_overlap("tests/regression/replay-golden-*", "tests/regression/README.md"))


class HardNoTests(unittest.TestCase):
    def test_hard_no_list_matches_sprint_coordination_paths(self) -> None:
        self.assertEqual(gate.HARD_NO_PATHS, HARD_NO)

    def test_named_surfaces_and_globs_that_cover_them_fail(self) -> None:
        bridge = "src/ProjectAegis.Delegation.UnityAdapter/Bridge/DelegationBridge.cs"
        result = gate.evaluate_surface(
            number=3,
            body=f"Closes DRG-3\nSurface: {bridge}\n",
            author="someone",
            files=["README.md"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertFalse(result.ok)
        self.assertIn(bridge, result.message)
        self.assertIn("sprint-coordination.mdc", result.message)

    def test_changed_replay_golden_data_fails_and_test_files_do_not(self) -> None:
        golden = gate.evaluate_surface(
            number=4,
            body="Closes DRG-4\nSurface: README.md\n",
            author="someone",
            files=["tests/regression/replay-golden-baltic-engage-2026-06-02.txt"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertFalse(golden.ok)
        self.assertIn("replay-golden-baltic-engage-2026-06-02.txt", golden.message)

        tests = gate.evaluate_surface(
            number=5,
            body="Closes DRG-5\nSurface: src/ProjectAegis.Delegation.Tests/Input/C2CommandIssuanceTests.cs\n",
            author="someone",
            files=["src/ProjectAegis.Delegation.Tests/Input/C2CommandIssuanceTests.cs"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertTrue(tests.ok, tests.message)

    def test_this_gate_surface_is_not_a_hard_no(self) -> None:
        result = gate.evaluate_surface(
            number=6,
            body=(
                "Closes DRG-776\n"
                "Surface: .github/workflows/pr-agent-gate.yml, "
                ".github/scripts/pr_agent_gate.py, "
                ".github/scripts/test_pr_agent_gate.py\n"
            ),
            author="drgaciw",
            files=[
                ".github/workflows/pr-agent-gate.yml",
                ".github/scripts/pr_agent_gate.py",
                ".github/scripts/test_pr_agent_gate.py",
            ],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertTrue(result.ok, result.message)

    def test_delegation_bridge_host_is_hard_no(self) -> None:
        changed = gate.evaluate_surface(
            number=30,
            body="Closes DRG-30\nSurface: README.md\n",
            author="someone",
            files=[HOST_CS],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertFalse(changed.ok)
        self.assertIn(HOST_CS, changed.message)

        declared = gate.evaluate_surface(
            number=31,
            body=f"Closes DRG-31\nSurface: {HOST_META}\n",
            author="someone",
            files=["README.md"],
            list_open_pulls=lambda: [],
            list_files=lambda _number: [],
        )
        self.assertFalse(declared.ok)
        self.assertIn(HOST_META, declared.message)


class DuplicateSurfaceTests(unittest.TestCase):
    def test_reports_the_other_pr_and_overlapping_paths(self) -> None:
        others = [
            {
                "number": 6,
                "title": "mine",
                "body": "Surface: .github/workflows/pr-agent-gate.yml\n",
            },
            {
                "number": 42,
                "title": "Other agent",
                "body": "Closes DRG-42\nSurface: .github/scripts/pr_agent_gate.py, src/Unique.cs\n",
                "draft": True,
            },
        ]

        def list_files(number: int) -> list[str]:
            if number == 42:
                return ["src/Shared.cs", "README.md"]
            return []

        result = gate.evaluate_surface(
            number=6,
            body="Closes DRG-776\nSurface: .github/scripts/pr_agent_gate.py\n",
            author="someone",
            files=["src/Shared.cs", ".github/workflows/pr-agent-gate.yml"],
            list_open_pulls=lambda: others,
            list_files=list_files,
        )
        self.assertFalse(result.ok)
        self.assertIn("#42", result.message)
        self.assertIn(".github/scripts/pr_agent_gate.py", result.message)
        self.assertIn("src/Shared.cs", result.message)
        self.assertNotIn("#6", result.message)

    def test_surface_path_overlaps_another_prs_changed_file(self) -> None:
        result = gate.evaluate_surface(
            number=7,
            body="Closes DRG-7\nSurface: src/ProjectAegis.Data/WriteGate/README.md\n",
            author="someone",
            files=["README.md"],
            list_open_pulls=lambda: [
                {"number": 8, "title": "data", "body": "Surface: docs/only.md\n"}
            ],
            list_files=lambda number: ["src/ProjectAegis.Data/WriteGate/README.md"]
            if number == 8
            else [],
        )
        self.assertFalse(result.ok)
        self.assertIn("#8", result.message)
        self.assertIn("src/ProjectAegis.Data/WriteGate/README.md", result.message)

    def test_no_overlap_passes(self) -> None:
        result = gate.evaluate_surface(
            number=9,
            body="Closes DRG-9\nSurface: docs/a.md\n",
            author="someone",
            files=["docs/a.md"],
            list_open_pulls=lambda: [
                {"number": 10, "title": "other", "body": "Surface: docs/b.md\n"}
            ],
            list_files=lambda _number: ["docs/b.md"],
        )
        self.assertTrue(result.ok, result.message)

    def test_stacked_child_does_not_collide_with_parent_surface_or_files(self) -> None:
        result = gate.evaluate_surface(
            number=941,
            body="Closes DRG-202\nSurface: src/ProjectAegis.Data/Evidence/EvidenceLedger.cs\n",
            author="someone",
            files=["src/ProjectAegis.Data/Evidence/EvidenceLedger.cs"],
            list_open_pulls=lambda: [
                {
                    "number": 940,
                    "title": "parent",
                    "body": "Closes DRG-201\nSurface: src/ProjectAegis.Data/Evidence/EvidenceLedger.cs\n",
                    "head_ref": "drgamtd/drg-201-introduce-typed-mission-thread-evidence-and",
                    "base_ref": "main",
                }
            ],
            list_files=lambda _number: ["src/ProjectAegis.Data/Evidence/EvidenceLedger.cs"],
            base_ref="drgamtd/drg-201-introduce-typed-mission-thread-evidence-and",
            head_ref="drgamtd/drg-202-implement-three-layer-combat-oracle",
        )
        self.assertTrue(result.ok, result.message)

    def test_stacked_pr_compares_against_its_own_base_sha_not_main(self) -> None:
        parent_sha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        main_sha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        head_sha = "cccccccccccccccccccccccccccccccccccccccc"
        seen: list[tuple[str, str]] = []

        def compare_files(base_sha: str, compare_head: str) -> list[str]:
            seen.append((base_sha, compare_head))
            if base_sha == main_sha:
                return ["src/ParentOnly.cs", "src/ChildOnly.cs"]
            return ["src/ChildOnly.cs"]

        files = gate.files_against_own_base(
            base_ref="stack-parent",
            base_sha=parent_sha,
            head_sha=head_sha,
            compare_files=compare_files,
            fallback_files=lambda: ["src/ParentOnly.cs", "src/ChildOnly.cs"],
        )
        self.assertEqual(files, ["src/ChildOnly.cs"])
        self.assertEqual(seen, [(parent_sha, head_sha)])
        self.assertNotIn(main_sha, [pair[0] for pair in seen])

        missing = gate.files_against_own_base(
            base_ref="stack-parent",
            base_sha="",
            head_sha=head_sha,
            compare_files=compare_files,
            fallback_files=lambda: ["should-not-use-main"],
        )
        self.assertEqual(missing, [])

    def test_stacked_parent_does_not_collide_with_child(self) -> None:
        result = gate.evaluate_surface(
            number=940,
            body="Closes DRG-201\nSurface: src/Shared.cs\n",
            author="someone",
            files=["src/Shared.cs"],
            list_open_pulls=lambda: [
                {
                    "number": 941,
                    "title": "child",
                    "body": "Closes DRG-202\nSurface: src/Shared.cs\n",
                    "head_ref": "stack-child",
                    "base_ref": "stack-parent",
                }
            ],
            list_files=lambda _number: ["src/Shared.cs"],
            base_ref="main",
            head_ref="stack-parent",
        )
        self.assertTrue(result.ok, result.message)

    def test_unrelated_pr_still_collides_when_stack_refs_are_present(self) -> None:
        result = gate.evaluate_surface(
            number=941,
            body="Closes DRG-202\nSurface: src/Shared.cs\n",
            author="someone",
            files=["src/Shared.cs"],
            list_open_pulls=lambda: [
                {
                    "number": 940,
                    "title": "parent",
                    "body": "Surface: src/ParentOnly.cs\n",
                    "head_ref": "stack-parent",
                    "base_ref": "main",
                },
                {
                    "number": 950,
                    "title": "foreign",
                    "body": "Surface: src/Shared.cs\n",
                    "head_ref": "other-feature",
                    "base_ref": "main",
                },
            ],
            list_files=lambda number: ["src/Shared.cs"] if number == 950 else ["src/ParentOnly.cs"],
            base_ref="stack-parent",
            head_ref="stack-child",
        )
        self.assertFalse(result.ok)
        self.assertIn("#950", result.message)
        self.assertNotIn("#940", result.message)

    def test_stack_related_walks_ancestors_and_descendants(self) -> None:
        pulls = [
            {"number": 1, "head_ref": "a", "base_ref": "main"},
            {"number": 2, "head_ref": "b", "base_ref": "a"},
            {"number": 3, "head_ref": "c", "base_ref": "b"},
            {"number": 9, "head_ref": "other", "base_ref": "main"},
        ]
        related = gate.stack_related_numbers(2, "a", "b", pulls)
        self.assertEqual(related, {1, 3})


class GitHubApiTests(unittest.TestCase):
    def test_next_link_and_pagination(self) -> None:
        self.assertEqual(
            gate.next_link('<https://example.test/p2>; rel="next", <https://example.test/p1>; rel="prev"'),
            "https://example.test/p2",
        )
        self.assertIsNone(gate.next_link(None))
        calls: list[str] = []

        def fetch(url: str) -> tuple[int, dict[str, str], str]:
            calls.append(url)
            if url.endswith("page=1"):
                headers = {"link": '<https://example.test/pulls?page=2>; rel="next"'}
                return 200, headers, json.dumps([{"number": 1}])
            return 200, {}, json.dumps([{"number": 2}])

        rows = gate.request_json_pages(fetch, "https://example.test/pulls?page=1")
        self.assertEqual([row["number"] for row in rows], [1, 2])
        self.assertEqual(len(calls), 2)

    def test_rate_limit_warns_and_permission_errors_fail(self) -> None:
        self.assertTrue(
            gate.is_rate_limited(403, {"x-ratelimit-remaining": "0"}, "API rate limit exceeded")
        )
        self.assertTrue(gate.is_rate_limited(429, {}, "secondary rate limit"))
        self.assertFalse(
            gate.is_rate_limited(403, {"x-ratelimit-remaining": "4000"}, "Resource not accessible by integration")
        )

        def list_open_pulls() -> list[dict[str, object]]:
            raise gate.RateLimited("primary rate limit")

        warned = gate.evaluate_surface(
            number=11,
            body="Closes DRG-11\nSurface: docs/a.md\n",
            author="someone",
            files=["docs/a.md"],
            list_open_pulls=list_open_pulls,
            list_files=lambda _number: [],
        )
        self.assertTrue(warned.ok)
        self.assertTrue(warned.warning)
        self.assertIn("RATE_LIMIT_WARN", warned.message)
        self.assertIn("rate limit", warned.message.lower())

        def list_files(_number: int) -> list[str]:
            raise gate.ApiError(403, "Resource not accessible by integration")

        failed = gate.evaluate_surface(
            number=12,
            body="Closes DRG-12\nSurface: docs/a.md\n",
            author="someone",
            files=["docs/a.md"],
            list_open_pulls=lambda: [{"number": 13, "title": "x", "body": "Surface: docs/b.md\n"}],
            list_files=list_files,
        )
        self.assertFalse(failed.ok)
        self.assertIn("403", failed.message)

    def test_rate_limit_delay_honours_headers_and_caps_under_two_minutes(self) -> None:
        now = 1_700_000_000.0
        self.assertEqual(gate.rate_limit_delay_seconds({"retry-after": "5"}, now), 5.0)
        self.assertEqual(gate.rate_limit_delay_seconds({"retry-after": "500"}, now), 60.0)
        self.assertLessEqual(gate.MAX_RATE_LIMIT_WAIT_SECONDS, 90)
        self.assertEqual(
            gate.rate_limit_delay_seconds({"x-ratelimit-reset": str(int(now + 10))}, now),
            10.0,
        )
        self.assertEqual(
            gate.rate_limit_delay_seconds({"x-ratelimit-reset": str(int(now + 10_000))}, now),
            60.0,
        )
        http_date = email.utils.formatdate(timeval=now + 30, usegmt=True)
        self.assertEqual(gate.rate_limit_delay_seconds({"retry-after": http_date}, now), 30.0)
        self.assertEqual(
            gate.rate_limit_delay_seconds(
                {"retry-after": "4", "x-ratelimit-reset": str(int(now + 50))},
                now,
            ),
            4.0,
        )
        self.assertEqual(gate.rate_limit_delay_seconds({}, now), 1.0)

    def test_rate_limit_retries_once_then_succeeds(self) -> None:
        calls: list[str] = []
        sleeps: list[float] = []
        url = "https://example.test/pulls?page=1"

        def fetch(target: str) -> tuple[int, dict[str, str], str]:
            calls.append(target)
            if len(calls) == 1:
                return 429, {"retry-after": "5", "x-ratelimit-remaining": "0"}, "rate limit"
            return 200, {}, json.dumps([{"number": 1}])

        rows = gate.request_json_pages(fetch, url, sleep=sleeps.append, clock=lambda: 1_700_000_000.0)
        self.assertEqual([row["number"] for row in rows], [1])
        self.assertEqual(calls, [url, url])
        self.assertEqual(sleeps, [5.0])

    def test_rate_limit_second_failure_warns_without_a_known_finding(self) -> None:
        calls: list[int] = []
        sleeps: list[float] = []

        def fetch(_url: str) -> tuple[int, dict[str, str], str]:
            calls.append(1)
            return 429, {"retry-after": "500"}, "secondary rate limit"

        with self.assertRaises(gate.RateLimited):
            gate.request_json_pages(
                fetch,
                "https://example.test/pulls?page=1",
                sleep=sleeps.append,
                clock=lambda: 1_700_000_000.0,
            )
        self.assertEqual(len(calls), 2)
        self.assertEqual(sleeps, [60.0])

        warned = gate.evaluate_surface(
            number=40,
            body="Closes DRG-40\nSurface: docs/a.md\n",
            author="someone",
            files=["docs/a.md"],
            list_open_pulls=lambda: (_ for _ in ()).throw(gate.RateLimited("still limited")),
            list_files=lambda _number: [],
        )
        self.assertTrue(warned.ok)
        self.assertTrue(warned.warning)
        self.assertIn("RATE_LIMIT_WARN", warned.message)
        with tempfile.TemporaryDirectory() as tmp:
            summary_path = Path(tmp) / "summary.md"
            previous = os.environ.get("GITHUB_STEP_SUMMARY")
            os.environ["GITHUB_STEP_SUMMARY"] = str(summary_path)
            try:
                stdout = io.StringIO()
                with redirect_stdout(stdout):
                    code = gate.emit(warned, "Duplicate Surface")
            finally:
                if previous is None:
                    os.environ.pop("GITHUB_STEP_SUMMARY", None)
                else:
                    os.environ["GITHUB_STEP_SUMMARY"] = previous
            self.assertEqual(code, 0)
            self.assertIn("::warning", stdout.getvalue())
            written = summary_path.read_text(encoding="utf-8")
            self.assertIn("RATE_LIMIT_WARN", written)

    def test_known_finding_still_fails_when_rate_limited(self) -> None:
        result = gate.evaluate_surface(
            number=41,
            body="Closes DRG-41\nSurface: README.md\n",
            author="someone",
            files=[HOST_CS],
            list_open_pulls=lambda: (_ for _ in ()).throw(gate.RateLimited("still limited")),
            list_files=lambda _number: [],
        )
        self.assertFalse(result.ok)
        self.assertIn(HOST_CS, result.message)
        self.assertNotIn("RATE_LIMIT_WARN", result.message)

    def test_declared_surface_overlap_fails_when_file_fetch_is_rate_limited(self) -> None:
        def list_files(number: int) -> list[str]:
            raise gate.RateLimited(f"still limited for {number}")

        result = gate.evaluate_surface(
            number=50,
            body="Closes DRG-50\nSurface: docs/shared.md\n",
            author="someone",
            files=["docs/ours-only.md"],
            list_open_pulls=lambda: [
                {"number": 60, "title": "unrelated", "body": "Surface: docs/unrelated.md\n"},
                {"number": 51, "title": "other", "body": "Closes DRG-51\nSurface: docs/shared.md\n"},
            ],
            list_files=list_files,
        )
        self.assertFalse(result.ok)
        self.assertIn("#51", result.message)
        self.assertIn("docs/shared.md", result.message)
        self.assertNotIn("RATE_LIMIT_WARN", result.message)

    def test_file_fetch_rate_limit_warns_when_declared_surfaces_do_not_overlap(self) -> None:
        result = gate.evaluate_surface(
            number=52,
            body="Closes DRG-52\nSurface: docs/a.md\n",
            author="someone",
            files=["docs/a.md"],
            list_open_pulls=lambda: [
                {"number": 53, "title": "other", "body": "Surface: docs/b.md\n"}
            ],
            list_files=lambda _number: (_ for _ in ()).throw(gate.RateLimited("still limited")),
        )
        self.assertTrue(result.ok)
        self.assertTrue(result.warning)
        self.assertIn("RATE_LIMIT_WARN", result.message)

    def test_client_lists_open_pulls_and_renames(self) -> None:
        pulls_url = gate.build_pulls_url("drgaciw/cmano-clone")
        files_url = gate.build_files_url("drgaciw/cmano-clone", 15)
        self.assertIn("state=open", pulls_url)
        self.assertIn("per_page=100", pulls_url)
        self.assertIn("/pulls/15/files", files_url)

        def fetch(url: str) -> tuple[int, dict[str, str], str]:
            if "/pulls?" in url or url.endswith("/pulls?state=open&per_page=100"):
                return 200, {}, json.dumps(
                    [{"number": 15, "title": "Draft", "body": "Surface: a.cs\n", "draft": True}]
                )
            return 200, {}, json.dumps(
                [{"filename": "new.cs", "previous_filename": "old.cs", "status": "renamed"}]
            )

        api = gate.GitHubApi("drgaciw/cmano-clone", "token", fetch=fetch)
        pulls = api.list_open_pulls()
        self.assertEqual(pulls[0]["number"], 15)
        self.assertTrue(pulls[0]["draft"])
        self.assertEqual(api.list_files(15), ["new.cs", "old.cs"])

        request = gate.build_request("https://api.github.com/repos/x/y/pulls", "secret-token")
        self.assertIsInstance(request, urllib.request.Request)
        self.assertEqual(request.get_header("Authorization"), "Bearer secret-token")
        self.assertEqual(request.get_header("User-agent"), "pr-agent-gate")
        self.assertNotIn("secret-token", request.get_header("User-agent"))


class PreflightTests(unittest.TestCase):
    PASSING_BODY = (
        "Closes DRG-769\n"
        "Surface: src/Foo.cs\n\n"
        "## Verification\n\n"
        "- [x] unit tests pass\n"
    )

    def test_preflight_passes_with_drg_exact_surface_and_checklist(self) -> None:
        result = gate.evaluate_preflight(
            title="ci: gate (DRG-769)",
            body=self.PASSING_BODY,
            files=["src/Foo.cs"],
            author="someone",
        )
        self.assertTrue(result.ok, result.message)

    def test_preflight_fails_without_drg_id_in_title_or_body(self) -> None:
        result = gate.evaluate_preflight(
            title="ci: gate",
            body="Surface: src/Foo.cs\n\n## Verification\n\n- [x] unit tests pass\n",
            files=["src/Foo.cs"],
            author="someone",
        )
        self.assertFalse(result.ok)
        self.assertIn("DRG-", result.message)

    def test_preflight_fails_on_wildcard_surface(self) -> None:
        result = gate.evaluate_preflight(
            title="ci: gate (DRG-769)",
            body="Closes DRG-769\nSurface: src/*\n\n## Verification\n\n- [x] unit tests pass\n",
            files=["src/Foo.cs"],
            author="someone",
        )
        self.assertFalse(result.ok)
        self.assertIn("src/*", result.message)
        self.assertIn("exact file paths", result.message.lower())

    def test_preflight_fails_without_dod_checklist(self) -> None:
        result = gate.evaluate_preflight(
            title="ci: gate (DRG-769)",
            body="Closes DRG-769\nSurface: src/Foo.cs\n",
            files=["src/Foo.cs"],
            author="someone",
        )
        self.assertFalse(result.ok)
        self.assertIn("checklist", result.message.lower())


class WorkflowContractTests(unittest.TestCase):
    def test_workflow_is_pull_request_only_and_unprivileged(self) -> None:
        workflow = REPO_ROOT / ".github" / "workflows" / "pr-agent-gate.yml"
        text = workflow.read_text(encoding="utf-8")
        self.assertIn("pull_request:", text)
        self.assertNotIn("pull_request_target", text)
        self.assertNotIn("workflow_dispatch", text)
        self.assertNotIn("actions/checkout", text)
        self.assertNotIn("self-hosted", text)
        self.assertNotIn("secrets.", text)
        self.assertIn("ubuntu-latest", text)
        self.assertIn("contents: read", text)
        self.assertIn("pull-requests: read", text)
        self.assertIn("timeout-minutes: 5", text)
        self.assertIn("cancel-in-progress: true", text)
        self.assertIn("github.event.pull_request.number", text)
        self.assertIn("DRG-id", text)
        self.assertIn("Duplicate Surface", text)
        self.assertIn("Preflight", text)
        self.assertIn(".github/scripts/pr_agent_gate.py", text)
        self.assertIn("fail-fast: false", text)
        self.assertIn("GATE_RUNTIME_SECONDS=", text)
        self.assertIn("RATE_LIMIT_WARN", text)
        start = text.index("python3 - <<'PY'\n") + len("python3 - <<'PY'\n")
        end = text.index("\n          PY\n", start)
        lines = []
        for line in text[start:end].splitlines():
            if line.startswith("          "):
                lines.append(line[10:])
            else:
                lines.append(line)
        compile("\n".join(lines) + "\n", "pr-agent-gate.yml", "exec")


if __name__ == "__main__":
    unittest.main()
