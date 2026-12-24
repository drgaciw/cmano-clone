# ADR-040: Decision — Conflict Management, Pre-Dispatch Deconfliction, and Wave Parallelization

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. This ADR does not grant Decision owner merge authority, ADR-status authority, or legal authority.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. HOTL review Next section assigns Decision the order of S2–S7 slices and the top 5 moves, and names Decision as the arbiter that replaced the retired judge. This docs PR edits no symbols.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B. Acceptance is **NEEDS_OWNER**.

## Summary

Parallel agent waves collide on shared files and on Surface overlap unless someone deconflicts before dispatch. This ADR records `@Decision`'s role and authority: conflict management, pre-dispatch shared-file deconfliction, optimization of wave shape, and wave parallelization. Decision does not merge, does not accept ADRs, and does not decide legal questions.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | N/A — delivery process |
| **Domain** | Core / agent coordination |
| **Knowledge Risk** | LOW |
| **References Consulted** | HOTL review 2026-12-24; ADR-032 (Decision ruling precedent); ADR-034; ADR-038; `docs/architecture/README.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | A wave dispatch names Decision's deconfliction result before agents branch |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-038 (forge and stack rules) for what "landed" means |
| **Enables** | Parallel waves that do not share Surfaces; ADR-035 registry work without Program.cs collisions |
| **Blocks** | Dispatching two agents onto overlapping Surfaces |
| **Ordering Note** | Placement: dedicated ADR-040, not folded into ADR-034 or ADR-038. ADR-034 is diff-tier authority. ADR-038 is forge and branch lifetime. Decision's dispatch role is a separate process decision. `docs/architecture/README.md` keeps ADR process in this folder |

## Context

### Problem Statement

The HOTL review asked Decision to sequence stranded slices and the top moves. Shared files (`Program.cs`, `ScenarioDocumentEditor`, hubs) serialize work when two Surfaces overlap. Without a named deconfliction authority, agents either collide or wait. Folding this role into ADR-034 would mix "what risk is this diff?" with "who may run in parallel?". Folding it into ADR-038 would mix forge rules with dispatch.

### Current State

- Decision already appears as a ruling body (ADR-031 soak scoring, ADR-032 NUnit 5, UAT arbiter).
- CMANO serializes Linear allocation in current sprint rules. This ADR records Decision's conflict and wave role for HOTL delivery; it does not rewrite Linear as the state store.
- Relayed owner approvals no longer count as ADR acceptance.

### Constraints

- drg remains owner for ADR status, merges (until he changes that), legal, secrets, branch deletion, branch protection, release GO, and visual acceptance.
- Decision cannot waive ADR-037's sequencing rule.
- Decision cannot accept ADR-039.

### Requirements

- Conflict management when two tasks claim the same files or the same decision.
- Pre-dispatch shared-file deconfliction against active Surfaces and open PRs.
- Optimization of wave shape (what can run together).
- Wave parallelization authority: Decision may authorize a wave whose Surfaces do not overlap.
- Explicit non-authority list.

## Decision

### 1. Role

`@Decision` (Decision) is the conflict-management and wave-parallelization authority for Project Aegis agent delivery.

### 2. Authority Decision has

1. **Conflict management.** When two lanes disagree on order, Surface, or interpretation of an already-accepted ADR, Decision rules. The ruling is recorded. It is not an ADR Status change.
2. **Pre-dispatch shared-file deconfliction.** Before a wave starts, Decision checks proposed Surfaces (including tests) against active work and open PR paths. Overlap means the later task waits or the Surface is split. Decision does not "read-then-write retry" a lock; a collision stops dispatch.
3. **Optimization.** Decision may reorder slices, split a Surface, or hold a task to reduce shared-file contention, without changing product scope.
4. **Wave parallelization.** Decision may authorize parallel dispatch of tasks whose Surfaces do not overlap and whose blockers are clear.

### 3. Authority Decision does not have

- Accept, amend, or supersede an ADR
- Merge to `main`
- Relax owner merge or CRITICAL gates (ADR-034 / ADR-037 sequencing)
- Legal findings or catalog-source policy (ADR-039)
- Replay hash changes, `DelegationBridge.Tick` edits, existing `CatalogWriteGate` write paths
- Branch or data deletion
- Branch protection or required-check swaps
- Release GO or final visual acceptance
- Owner confirmation of ADR-030 or any other ADR

### 4. Relationship to other HOTL ADRs

- ADR-034 decides tier of a diff. Decision does not retier a Tier 3 change into Tier 0.
- ADR-035 removes a class of CLI collisions. Decision still deconflicts remaining shared files.
- ADR-038 defines forge and stack completion. Decision orders reconciliation work; it does not declare a stack done unless commits are on `main` or drg retired the slice.
- ADR-036: Decision may score agent-owned UAT criteria. Pixel acceptance stays with drg.

## Alternatives Considered

### Alternative 1: Fold into ADR-034

- **Rejection Reason**: Risk tiers and dispatch deconfliction are different decisions. Mixing them hides Decision's non-authority list.

### Alternative 2: Fold into ADR-038

- **Rejection Reason**: Forge and branch lifetime are repository rules. Wave dispatch is a coordination role.

### Alternative 3: Leave the role informal

- **Rejection Reason**: The HOTL review asked for the role to be codified.

## Consequences

### Positive

- Waves have a named deconfliction step.
- Decision's ceiling is written down, so agents do not treat a Decision ruling as owner acceptance.

### Negative

- Dispatch waits on Decision's deconfliction pass.
- A wrong deconfliction still needs owner escalation for Tier 3 items.

### Neutral

- Linear remains the delivery-state store where current sprint rules say so.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Decision ruling treated as ADR acceptance | Medium | High | Non-authority list |
| Wave dispatched without deconfliction | Medium | High | Decision §2 is a precondition |
| Decision asked to settle ADR-039 | Low | High | Legal stays with drg + counsel |

## Performance Implications

None.

## Migration Plan

1. Accept this ADR (owner).
2. Require a Decision deconfliction note on multi-agent waves.
3. Keep ADR-034 / ADR-038 as separate records.

**Rollback plan**: Revert this Proposed ADR. Informal coordination remains.

## Validation Criteria

- [ ] Multi-agent waves record Decision deconfliction before dispatch.
- [ ] No Decision note is cited as ADR acceptance or as a merge.
- [ ] Index lists ADR-040 separately from ADR-034 and ADR-038.

## GDD Requirements Addressed

Foundational — no GDD requirement.

## Related

- [ADR-032](adr-032-headless-nunit-5-unity-bundled-nunit.md)
- [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md)
- [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md)
- [ADR-036](adr-036-commit-bound-evidence-and-batched-acceptance.md)
- [ADR-038](adr-038-forge-of-record-branch-lifetime-and-stack-rules.md)
- [ADR-039](adr-039-catalog-source-and-clean-room-policy.md)
- `docs/architecture/README.md`
