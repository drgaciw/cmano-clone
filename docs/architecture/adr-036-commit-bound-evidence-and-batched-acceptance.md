# ADR-036: Commit-Bound Evidence and Batched Acceptance

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. Visual acceptance remains an owner gate. This ADR does not waive DRG-208.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. `production/qa/uat-dod-rubric.md` still named a retired judge; Stage 1B updates that rubric to Decision. This docs PR edits no symbols.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B from the 2026-12-24 HOTL review. Acceptance is **NEEDS_OWNER**.

## Summary

Evidence that is not tied to an exact commit cannot support a merge or a later visual review. This ADR proposes commit-bound evidence, headless proof as the merge input, and batched owner visual acceptance. Unaccepted player-visible work stays marked and stays out of releases.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS client + .NET 11 headless |
| **Domain** | QA / acceptance |
| **Knowledge Risk** | LOW |
| **References Consulted** | DoD items 9 and 11; UAT rubric; ADR-027; HOTL review 2026-12-24 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Evidence artifacts name the head SHA they were taken on |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-010 (UI is a client); ADR-027 (Editor MCP is not verification authority) |
| **Enables** | Batched Play Mode review; ADR-034 tier 0/1 headless merge once ADR-037 is required |
| **Blocks** | Treating a screenshot from another SHA as evidence for this PR |
| **Ordering Note** | Headless proof can merge work as unaccepted. Release still needs owner visual acceptance |

## Context

### Problem Statement

DoD item 9 holds player-visible changes for owner Play Mode acceptance on each PR. Unity Editor evidence often needs a local machine. Agents can produce headless proof in CI. Mixing those two clocks serializes work that is already proven headless, and it lets evidence drift off the commit under review.

### Current State

- Headless `dotnet test`, ReplayGolden, and PlayModeSmokeHarness are the CI authority.
- Owner Play Mode acceptance is per player-visible PR.
- The UAT rubric already makes 12 of 13 checks agent-verifiable and leaves pixel acceptance to the owner. The arbiter is Decision, not the retired judge.

### Constraints

- Agent MCP screenshots never count as owner Play Mode sign-off (DRG-208).
- Replay hash and goldens stay unchanged unless a golden ADR says otherwise.
- No relaxation of owner merge takes effect until ADR-037's checks are live and required.

### Requirements

- Evidence names the exact commit.
- Headless proof can support merge of unaccepted work.
- Visual acceptance is batched.
- Unaccepted work stays marked and out of releases.

## Decision

1. **Evidence is commit-bound.** Test logs, hashes, screenshots, and oracle output cite the head SHA they were produced on. Evidence from another SHA is not evidence for this PR.
2. **Headless proof allows merge of unaccepted work**, once drg accepts this ADR and ADR-037's checks are required. Player-visible work that has not had owner visual acceptance is marked **unaccepted**.
3. **Visual acceptance is batched.** The owner reviews a set of unaccepted changes against commit-bound screenshots or Play Mode notes. DRG-208 remains the owner gate.
4. **Unaccepted work stays out of releases.** A release candidate lists unaccepted player-visible changes; release GO requires that list to be empty or explicitly waived by drg.
5. **Decision scores agent-owned UAT criteria.** Pixel acceptance (UAT C10) stays owner-only.

## Alternatives Considered

### Alternative 1: Keep per-PR owner Play Mode acceptance

- **Rejection Reason**: Serializes visible work on one human and one Editor machine.

### Alternative 2: Treat agent screenshots as acceptance

- **Rejection Reason**: DRG-208. Agent evidence supplements; it does not replace owner sign-off.

### Alternative 3: Block merge until visual acceptance

- **Rejection Reason**: Headless proof already gates determinism. Visual review can batch.

## Consequences

### Positive

- Headless-complete work can land without waiting for the next Editor session.
- Reviewers can tell which SHA a screenshot belongs to.

### Negative

- `main` may contain unaccepted player-visible work until the next owner batch.
- Release notes must list unaccepted items.

### Neutral

- Headless CI remains the merge gate for determinism.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Unaccepted work ships | Medium | High | Release rule in Decision §4 |
| Evidence from a stale SHA | Medium | Medium | Commit-bound rule; CI on exact head |
| Agents skip owner visual review | Medium | High | Unaccepted mark; DRG-208 unchanged |

## Performance Implications

None.

## Migration Plan

1. Accept this ADR (owner).
2. Require evidence SHAs in PR bodies.
3. Mark player-visible merges unaccepted until the owner batch.
4. Keep C10 owner-only on the UAT rubric.

**Rollback plan**: Return to per-PR owner Play Mode acceptance.

## Validation Criteria

- [ ] PR evidence cites the head SHA.
- [ ] Unaccepted player-visible work is marked.
- [ ] Releases do not include unaccepted work without an owner waiver.
- [ ] UAT rubric names Decision as arbiter.

## GDD Requirements Addressed

Foundational — no GDD requirement. Constrains how player-visible work is accepted.

## Related

- [ADR-027](adr-027-unity-editor-mcp-stack.md)
- [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md)
- [ADR-037](adr-037-architecture-fitness-checks-as-required-ci-gates.md)
- `production/qa/uat-dod-rubric.md`
- DRG-208
