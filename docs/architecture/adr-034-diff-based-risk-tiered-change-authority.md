# ADR-034: Diff-Based Risk-Tiered Change Authority

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. This ADR does not take effect on merge of this draft. **No relaxation of owner merge or CRITICAL gates takes effect until ADR-037's mechanical checks are live and required on GitHub.** Until that condition holds, today's rules stay in force: GitNexus CRITICAL blocks merge until the owner clears it, named hard-no files need owner sign-off, and only drg merges.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. Evidence is the read-only HOTL ADR review of the same date. This docs PR edits no symbols.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B from the 2026-12-24 HOTL parallel-review report. Acceptance is **NEEDS_OWNER**. Relayed or agent approvals do not accept this ADR.

## Summary

Owner stops today fire because a file is highly connected, not because of what the diff does. This ADR proposes replacing that centrality stop with four risk tiers read from the diff. Tiers 0 and 1 may later merge without a per-PR owner stop only after ADR-037's checks are required. Tier 3 stays with drg.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS client (6000.3.27f2) + .NET 11 headless (SDK 11.0.100) |
| **Domain** | Core / change authority (no runtime code) |
| **Knowledge Risk** | LOW — process and gate policy |
| **References Consulted** | `docs/engineering/definition-of-done.md`; frozen-hub addendum; ADR-033; ADR-037 (Proposed); HOTL review 2026-12-24 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | ADR-037 checks live and required on GitHub before any tier below 3 changes merge authority |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-037 (Proposed) — mechanical checks must be live and required before this ADR relaxes any owner or CRITICAL gate |
| **Enables** | ADR-033 single-batch approval; later retirement of the frozen-hub blanket freeze after the ADR-033 batch lands |
| **Blocks** | Any claim that CRITICAL impact alone is no longer a merge stop |
| **Ordering Note** | Draft ADR-034, ADR-035, and ADR-037 together. Implement ADR-037 checks before relying on these tiers. Decision's wave and Surface deconfliction is ADR-040 |

## Context

### Problem Statement

DoD item 3 treats GitNexus CRITICAL as a merge stop until the owner clears it. Nearly every shared file is rated CRITICAL because of fan-out, including files a given PR may not even edit in a risky method. DoD item 4 then names whole files as hard-no. Parallel agents therefore wait on the owner for routine, low-risk diffs, while the checks that would justify stepping back are advisory or missing.

### Current State

- CRITICAL impact blocks merge until drg clears it.
- Ten named files need owner sign-off for any edit.
- `SimulationSession` is a frozen hub "through Release v1.0".
- Only the owner merges.
- The HOTL review (2026-12-24) found commit counts on those hubs are low; the delay is rules and avoidance, not a high rate of recorded merge conflicts.

### Constraints

- Replay hash `17144800277401907079`, ReplayGolden 6/6, `DelegationBridge.Tick`, and existing `CatalogWriteGate` write paths stay owner-gated.
- ADR status, legal questions, secrets, branch or data deletion, branch protection, release GO, and final visual acceptance stay with drg.
- This ADR does not change in-game Human-On-The-Loop authority (requirement draft 24) or ADR-023.
- Docs-only draft. No workflow or ruleset change lands here.

### Requirements

- Authority follows the diff, not the historical centrality of a touched type.
- Protected methods stay protected even when the surrounding file is otherwise editable.
- No tier below 3 weakens owner merge or CRITICAL gates until ADR-037 is live and required.

## Decision

### 1. Hard sequencing rule

**No relaxation of owner merge or CRITICAL gates takes effect until ADR-037's mechanical checks are live and required on GitHub.** Accepting this ADR, merging this draft, or citing these tiers in a PR body does not by itself change merge authority.

### 2. Tiers

| Tier | Diff | Needs, once ADR-037 is live and required |
|------|------|------------------------------------------|
| **0** | Docs, tests, or new files with no shared-file edits | Green required checks |
| **1** | A new registered command, projection, or validator (ADR-035 / ADR-009 pattern) | Tier 0 plus contract tests and unchanged replay hash |
| **2** | Edits to shared files outside protected methods, and proven move-only splits | Tier 1 plus independent agent review; owner sees a digest |
| **3** | Anything on the always-owner list below | Owner approval before merge |

Whether tiers 0 and 1 may merge without drg is his decision at acceptance. Today only drg merges. This Proposed text does not grant that permission.

### 3. Always stay with drg (Tier 3)

- ADR status changes
- Replay hash changes and golden re-bless
- `DelegationBridge.Tick` and existing `CatalogWriteGate` write paths
- Production catalog promotion
- Legal questions
- Secrets
- Branch or data deletion
- Branch protection and required-check swaps
- Release GO
- Final visual acceptance

### 4. What this replaces, and what it does not

- Replaces "CRITICAL because the symbol is central" as an automatic owner stop, after ADR-037 is required.
- Does not replace GitNexus `impact` before a symbol edit. Impact remains mandatory evidence.
- Does not authorize `DelegationBridge.Tick` edits, `CatalogWriteGate` write-path edits, or ReplayGolden re-bless.
- The frozen-hub addendum stays in force until the ADR-033 batch lands and drg accepts a follow-on that retires the blanket freeze. This Proposed ADR does not retire that addendum.

### 5. Protected methods, not whole files

Once ADR-037's protected-method diff guard is required, owner sign-off attaches to the risky methods (bridge tick/hotpath, existing write-gate write paths, and other methods the guard names), not to every line of a large host file. Until that guard is required, DoD item 4 stays as written.

## Alternatives Considered

### Alternative 1: Keep CRITICAL-means-stop

- **Description**: Leave DoD item 3 unchanged.
- **Pros**: No new gate machinery.
- **Cons**: Parallel work keeps waiting on centrality ratings.
- **Rejection Reason**: The review's top owner-stop is this rule.

### Alternative 2: Let agents merge any green PR

- **Description**: Drop owner merge for every tier.
- **Pros**: Maximum throughput.
- **Cons**: Removes the owner's hold on hash, bridge, write gate, legal, and release.
- **Rejection Reason**: Those items stay Tier 3.

### Alternative 3: Encode tiers only in AGENTS.md

- **Description**: Skip an ADR.
- **Pros**: Faster to edit.
- **Cons**: Status-change and authority rules belong in the ADR set (`docs/architecture/README.md`).
- **Rejection Reason**: Change authority is an architecture decision.

## Consequences

### Positive

- Owner attention moves to diffs that can change world truth, catalog writes, or release state.
- ADR-033 can later collapse ten per-PR stops into one batch, behind a move-only check.

### Negative

- Until ADR-037 is required, this ADR changes nothing operational. That delay is intentional.
- Mis-tiering a diff is a process defect; the mechanical checks are the mitigation, not reviewer memory.

### Neutral

- GitNexus impact reports stay required. Their risk labels become evidence for the tier, not an automatic stop, after the sequencing rule is met.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Tiers cited before ADR-037 is required | Medium | High | Sequencing rule in Status and Decision §1. Current DoD stays in force |
| A Tier 2 "move-only" split that is not move-only | Medium | High | ADR-037 move-only check; hash unchanged; empty bridge diff |
| Agents treat Proposed as Accepted | Medium | High | Status stays Proposed until drg accepts in his own words |

## Performance Implications

None. Process only.

## Migration Plan

1. Land this ADR as Proposed (this draft).
2. Land ADR-037 checks and make them required (later, NEEDS_OWNER).
3. drg decides whether tiers 0 and 1 may merge without him.
4. After the ADR-033 batch lands, consider retiring the frozen-hub blanket freeze in a separate docs-only Status/amendment PR.

**Rollback plan**: Leave Status Proposed, or revert the docs PR. No runtime change.

## Validation Criteria

- [ ] Status remains Proposed until drg accepts or rejects in his own words.
- [ ] No PR claims a relaxed CRITICAL or owner-merge rule before ADR-037 checks are required on GitHub.
- [ ] Tier 3 list matches the always-owner set in this ADR.

## GDD Requirements Addressed

Foundational — no GDD requirement. Enables parallel agent work without changing sim, catalog, or C2 contracts.

## Related

- [ADR-033](adr-033-large-file-split-and-delegation-namespace-cycles.md)
- [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md)
- [ADR-036](adr-036-commit-bound-evidence-and-batched-acceptance.md)
- [ADR-037](adr-037-architecture-fitness-checks-as-required-ci-gates.md)
- [ADR-038](adr-038-forge-of-record-branch-lifetime-and-stack-rules.md)
- [ADR-040](adr-040-decision-conflict-management-and-wave-parallelization.md)
- [Frozen-hub addendum](adr-simulation-session-frozen-hub-spirit1-2026-06-20.md)
- `docs/engineering/definition-of-done.md`
