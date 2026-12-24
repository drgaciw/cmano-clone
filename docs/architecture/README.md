# Architecture docs

Living architecture for Project Aegis. Start with [architecture.md](architecture.md) (assembly map + ADR index through ADR-040) and [architecture-traceability-index.md](architecture-traceability-index.md).

| ADR | Title | Status |
|-----|-------|--------|
| [ADR-031](adr-031-one-ci-system-github-actions-hosted.md) | One CI system: GitHub Actions hosted; Buildkite retired after parity | **Proposed** |
| [ADR-032](adr-032-headless-nunit-5-unity-bundled-nunit.md) | Headless tests on NUnit 5; Unity keeps bundled NUnit | **Accepted** |
| [ADR-033](adr-033-large-file-split-and-delegation-namespace-cycles.md) | Large-file split and Delegation namespace cycles | **Proposed** |
| [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md) | Diff-based risk-tiered change authority | **Proposed** |
| [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md) | CLI command registry and shared-file splits | **Proposed** |
| [ADR-036](adr-036-commit-bound-evidence-and-batched-acceptance.md) | Commit-bound evidence and batched acceptance | **Proposed** |
| [ADR-037](adr-037-architecture-fitness-checks-as-required-ci-gates.md) | Architecture fitness checks as required CI gates | **Proposed** |
| [ADR-038](adr-038-forge-of-record-branch-lifetime-and-stack-rules.md) | Forge of record, branch lifetime, and stack rules | **Proposed** |
| [ADR-039](adr-039-catalog-source-and-clean-room-policy.md) | Catalog source and clean-room policy (placeholder) | **Proposed — NEEDS_OWNER + legal counsel** |
| [ADR-040](adr-040-decision-conflict-management-and-wave-parallelization.md) | Decision: conflict management and wave parallelization | **Proposed** |

**Stage 1B (2026-12-24):** ADR-034–038 and ADR-040 are Proposed pending drg's review. ADR-039 is a legal placeholder only. No relaxation of owner merge or CRITICAL gates takes effect until ADR-037's mechanical checks are live and required on GitHub. Decision's role is ADR-040, not folded into ADR-034 or ADR-038.

## ADR status-change convention (DRG-771 / CMA-28)

**ADR Status changes go in their own docs-only PR, never inside a feature PR, and never with backdating.**

| Rule | Detail |
|------|--------|
| Separate PR | Flip `Proposed` → `Accepted` / `Deferred` / `Superseded` / `Rejected` only in a PR whose Surface is ADR markdown (and optional index/README pointers). Do not bury Status edits inside code, test, or Unity feature PRs. |
| No backdating | Record the actual decision date (CT) when Status changes. Do not rewrite historical Status lines to look accepted earlier than the decision. |
| Index sync | When Status changes, update the matching row in [architecture.md](architecture.md) § ADR Index in the **same** docs-only PR (or an immediately following docs-only PR). Do not leave the index stale across a Status flip. |
| Traceability | Prefer a one-line note in [architecture-traceability-index.md](architecture-traceability-index.md) when an ADR gains or loses coverage weight; still docs-only. |

Recorded 2026-11-16 under owner go *"Accept jev's calls"* (DRG-771 §8 item 5 / Lane A). This file is the home for the convention; feature lanes must not restate or weaken it.
