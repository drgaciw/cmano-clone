# ADR-038: Forge of Record, Branch Lifetime, and Stack Rules

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. This ADR deletes no branch and changes no ruleset.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. HOTL review: 155 remote branches; 138 not contained in `main`. PRs #909–#914 merged into each other's bases; `main` received #908 only. Combined branch `sprint/s7-c2-interrupt-deeplink` holds commits `main` lacks. This docs PR edits no symbols.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B from the 2026-12-24 HOTL review. Branch deletion, merge-queue enablement, and drift-limit numbers are **NEEDS_OWNER**.

## Summary

GitHub is already the forge of record in practice; Cursor Origin is an inbound mirror. No ADR said so. Stacked PRs that merge into each other can look finished while `main` lacks the work. This ADR proposes GitHub as forge of record, "done" only when commits are on `main`, a drift limit, optional merge queue, and a stale-branch list that drg approves before any deletion.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | N/A — repository process |
| **Domain** | Core / source control |
| **Knowledge Risk** | LOW |
| **References Consulted** | HOTL review 2026-12-24 §§2 and 7; ADR-031 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | A stack is not closed until `git merge-base --is-ancestor <stack-tip> origin/main` |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-031 (CI system) for required checks on the forge of record |
| **Enables** | Honest stack closeout; ADR-040 wave planning against `main` |
| **Blocks** | Treating a merge into a sibling sprint branch as landed |
| **Ordering Note** | Decision orders S2–S7 slice reconciliation (ADR-040). This ADR records the forge and lifetime rules |

## Context

### Problem Statement

Work can merge on GitHub and still be absent from `main`. Long-lived branches drift. Most remote branches belong to closed or squash-merged PRs. Agents re-port stranded slices (#940 ports #913). Without a forge and lifetime rule, "merged" is ambiguous.

### Current State

- GitHub hosts PRs, required checks, and `main`.
- Cursor Origin mirrors inbound.
- Graphite is initialized; this Stage 1B draft does not use `gt`.
- Median PR open time is short; the slowest tenth is long. Batched owner merge may fit; cause is unproven.

### Constraints

- Branch deletion is owner-only.
- No force-push or rebase of an owner stack after review starts (DoD item 10).
- This ADR does not reconcile the S2–S7 stack; it records the rule that those slices are not done until they are on `main` or explicitly retired.

### Requirements

- Name the forge of record.
- Define stack completion.
- Set a drift limit (owner picks the number at acceptance).
- Consider a merge queue.
- List stale branches for owner-approved deletion.

## Decision

1. **Forge of record is GitHub** (`drgaciw/cmano-clone`). Origin is an inbound mirror. Required checks and merge state are read from GitHub.
2. **A stack is done only when its commits are on `main`**, or when drg explicitly retires each slice. A merge into another feature or sprint branch is not done.
3. **Drift limit.** A working branch that falls more than the owner-chosen number of commits behind `main` must restack or close before new work lands on it. The numeric limit is **NEEDS_OWNER** at acceptance. Until then, agents report drift; they do not invent a number that authorizes deletion.
4. **Merge queue.** Consider a GitHub merge queue for `main`. Enabling it is **NEEDS_OWNER**.
5. **Stale branches.** Produce a list of remote branches not contained in `main`. drg approves deletions. Agents do not delete branches under this Proposed ADR.
6. **S2–S7 stranded stack.** Reconcile slice by slice, or retire each slice explicitly. Decision orders that work (ADR-040). This ADR does not land those commits.

## Alternatives Considered

### Alternative 1: Leave forge implicit

- **Rejection Reason**: Agents already treat GitHub as truth; the missing ADR is the defect.

### Alternative 2: Make Origin the forge of record

- **Rejection Reason**: Required checks and `main` live on GitHub today.

### Alternative 3: Auto-delete merged branches

- **Rejection Reason**: Branch deletion stays with drg.

## Consequences

### Positive

- "Merged" means on `main`.
- Stale-branch cleanup waits on an owner-approved list.

### Negative

- Reconciling S2–S7 is real work, not a docs flip.
- A drift limit will force restacks.

### Neutral

- Graphite may still be used by humans; this ADR does not require `gt`.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Agents delete branches from the list without approval | Low | High | Deletion is Tier 3 / owner-only |
| Stack marked done after merge to a sibling branch | Medium | High | Decision §2 ancestor check |
| Drift limit set without owner | Medium | Medium | Number stays NEEDS_OWNER |

## Performance Implications

None.

## Migration Plan

1. Accept this ADR (owner), including the drift-limit number.
2. Inventory stale branches; owner approves deletions.
3. Reconcile or retire S2–S7 slices under ADR-040 ordering.
4. Optionally enable a merge queue.

**Rollback plan**: Revert the docs ADR. No branch is deleted by this draft.

## Validation Criteria

- [ ] Index and README name GitHub as forge of record after acceptance.
- [ ] Open stacks are not closed until commits are on `main` or slices are retired.
- [ ] No branch deletion without drg's approval.

## GDD Requirements Addressed

Foundational — no GDD requirement.

## Related

- [ADR-031](adr-031-one-ci-system-github-actions-hosted.md)
- [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md)
- [ADR-036](adr-036-commit-bound-evidence-and-batched-acceptance.md)
- [ADR-040](adr-040-decision-conflict-management-and-wave-parallelization.md)
