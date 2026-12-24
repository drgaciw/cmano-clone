# ADR-037: Architecture Fitness Checks as Required CI Gates

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. This ADR does not add workflows, ruleset entries, or required checks. Those land in later implementation PRs after acceptance. **Until the checks named here are live and required on GitHub, no relaxation of owner merge or CRITICAL gates takes effect** (see ADR-034).

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. Live main ruleset (review): required checks `buildkite/cmano-clone`, `Build and test`, and `tools/qa-gauntlet pytest`. `pr-agent-gate` is not required. Bridge hotpath and hash greps in `tools/buildkite/dotnet-ci.sh` are informational (`|| true`); tests enforce the hash. This docs PR edits no workflows.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B from the 2026-12-24 HOTL review. Required-check swaps and ADR-031 Phase 2 are **NEEDS_OWNER**, in drg's own words.

## Summary

The checks that would let the owner step back from routine diffs are advisory, printed only, or missing. This ADR proposes making architecture fitness checks real and required: protected-method diff guard, move-only check, command and scenario schema contract tests, and a stack-aware overlap check. It also records the open choice of whether inspect and oracle become required.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS client + .NET 11 headless |
| **Domain** | CI / architecture fitness |
| **Knowledge Risk** | LOW |
| **References Consulted** | ADR-031; DoD; `src/ProjectAegis.Data.Tests/Architecture/`; HOTL review 2026-12-24 §5 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Each named check fails closed on a fixture PR before it is marked required |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-031 (Proposed) for the CI system of record after parity |
| **Enables** | ADR-034 tiers; ADR-033 single-batch approval; ADR-036 headless merge of unaccepted work |
| **Blocks** | Any relaxation of owner merge or CRITICAL gates |
| **Ordering Note** | Build the move-only and protected-path checks before relying on ADR-034 or the ADR-033 batch |

## Context

### Problem Statement

Protected-file rules are not a required GitHub check. "Zero DelegationBridge hotpath edits" is a printed count. DoD requires inspect and oracle; GitHub does not. Stacked PRs can fail Duplicate Surface against their own parent (#941 vs #940). ADR-018, ADR-019, and ADR-020 still have open tests. Without required mechanical checks, replacing CRITICAL-means-stop would remove a human gate and put nothing in its place.

### Current State

Present as NUnit architecture tests: namespace cycle baselines, project reference pins, AI host boundary, no dynamic execution, Unity sim-import ban, derived-only invariants. No NetArchTest / ArchUnit / Roslyn analyzer rules. Hash is enforced by tests, not by the informational grep.

### Constraints

- This docs PR changes no `.yml` / `.yaml`.
- Required-check changes are owner-only.
- Replay hash stays asserted by tests.
- ADR-031 soak and Buildkite retirement stay on ADR-031's plan.

### Requirements

- Protected-method diff guard
- Move-only check
- Command and scenario schema contract tests
- Stack-aware overlap check
- Owner decides whether inspect and oracle are required

## Decision

1. **Sequencing.** ADR-034 and the ADR-033 batch must not relax owner or CRITICAL gates until the checks in this ADR are live **and** required on GitHub.
2. **Protected-method diff guard.** Fail a PR that edits named protected methods (`DelegationBridge.Tick` / hotpath methods, existing `CatalogWriteGate` write paths, and other methods the guard lists) unless the PR carries owner sign-off. Whole-file hard-no lists shrink to those methods once the guard is required.
3. **Move-only check.** Fail an ADR-033 split PR unless the diff is a proven move (characterization tests green, replay hash unchanged, empty `DelegationBridge` diff).
4. **Contract tests.** Command registry (ADR-035) and scenario schema changes get contract tests that fail when usage, MCP manifest, or schema drift.
5. **Stack-aware overlap check.** Duplicate Surface compares against `main` and against sibling stacks without treating a parent PR's Surface as a foreign collision.
6. **Open owner choice.** Whether `inspect` and `oracle` become required checks is **NEEDS_OWNER**. This Proposed ADR does not decide it.
7. **Named follow-on tests** (implementation later, not this PR): ADR-018 world-hash unchanged; ADR-019 architecture test that new AAR APIs take `IReadOnlyOrderLog`; ADR-020 projection and tolerance tests; ADR-029 `SessionCommandFacadeInventoryTests` as a named required test once that façade is on `main`.

## Alternatives Considered

### Alternative 1: Keep checks advisory

- **Rejection Reason**: Advisory checks cannot replace an owner stop.

### Alternative 2: Make every current optional workflow required at once

- **Rejection Reason**: Inspect and oracle required-status is an owner choice; this ADR records the choice instead of silently flipping it.

### Alternative 3: Rely on GitNexus CRITICAL alone

- **Rejection Reason**: Centrality is not diff risk (ADR-034).

## Consequences

### Positive

- Owner merge policy can later follow ADR-034 tiers with mechanical proof.
- ADR-033 batch approval has a move-only gate.

### Negative

- New required checks add CI time and fixture maintenance.
- A false-positive guard blocks a legitimate PR until the guard is fixed.

### Neutral

- Existing architecture NUnit tests stay.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Tiers used before checks are required | Medium | High | Hard sequencing rule |
| Guard misses a protected method rename | Medium | High | Guard keys on method identity; tests include rename fixtures |
| Stack overlap false positive | Medium | Medium | Stack-aware comparison |

## Performance Implications

| Metric | Before | Expected After | Budget |
|--------|--------|---------------|--------|
| Blocking gate wall-clock | Current required set | Plus fitness checks | Stay within ADR-031's 2× Buildkite budget |

## Migration Plan

1. Accept this ADR (owner).
2. Implement each check as a non-required job; prove fail-closed fixtures.
3. Owner adds the checks to the ruleset.
4. Only then may ADR-034 tiers change merge authority.

**Rollback plan**: Remove the checks from the ruleset; current required set remains.

## Validation Criteria

- [ ] Each named check has a fail-closed fixture.
- [ ] Checks are required on GitHub before any ADR-034 relaxation.
- [ ] Inspect/oracle required-status is recorded as an owner decision, not assumed.

## GDD Requirements Addressed

Foundational — no GDD requirement. Protects determinism, bridge, and catalog invariants in CI.

## Related

- [ADR-031](adr-031-one-ci-system-github-actions-hosted.md)
- [ADR-033](adr-033-large-file-split-and-delegation-namespace-cycles.md)
- [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md)
- [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md)
- [ADR-018](adr-018-sensor-side-picture-datalink.md)
- [ADR-019](adr-019-agentic-aar-readonly-order-log.md)
- [ADR-020](adr-020-logistics-fuel-model.md)
