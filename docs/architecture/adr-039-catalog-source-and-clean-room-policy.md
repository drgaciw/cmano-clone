# ADR-039: Catalog Source and Clean-Room Policy

## Status

**Proposed — NEEDS_OWNER + legal counsel.** 2026-12-24. This file is a problem-statement placeholder only. It does **not** accept, endorse, or enforce a catalog legal policy. It makes **no legal finding**. It does not authorize or forbid any catalog source. drg and legal counsel decide.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. ADR-013 remains **Proposed** and covers CMO scenario *import* only. This docs PR edits no catalog data and no CI policy.

## Decision Makers

Owner / Technical Director (drg amtd) **and legal counsel**. Engineering agents must not treat this placeholder as a decision.

## Summary

Agents currently cannot tell which sources may feed the shipped catalog, what provenance must be recorded, or what CI should check. ADR-013 does not answer that question. This placeholder records the open problem and stops. No policy is chosen here.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | N/A — policy placeholder |
| **Domain** | Data / catalog governance |
| **Knowledge Risk** | LOW for the problem statement; legal outcome is unknown |
| **References Consulted** | ADR-013; ADR-006; ADR-011; ADR-030; HOTL review 2026-12-24 §6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | None until drg and counsel decide |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | Owner + legal counsel decision |
| **Enables** | A later accepted catalog-source policy, if one is written |
| **Blocks** | Treating this file as authorization to ingest or to ban a source |
| **Ordering Note** | ADR-013 stays limited to scenario import and stays Proposed. This placeholder does not amend ADR-013's legal stance |

## Context

### Problem Statement

The HOTL review recorded a documentation conflict, not a legal conclusion:

- ADR-013 covers CMO scenario *import* and is still Proposed. Its 2026-09-01 target decision date has passed.
- Some repo docs cite ADR-013 as a "dual-track firewall" for catalog content. ADR-013's text is about scenario import.
- ADR-013 bars proprietary CMO database content in an importer. Separately, Track B loads public web pages into `aegis_public_corpus.db` (Git LFS). CI today blocks tracked `.db3` files.
- Whether any given catalog source is acceptable is a question for drg and legal counsel.

This ADR does not resolve that question.

### Current State

No accepted ADR states catalog-source policy, provenance fields, or CI checks for catalog origin. ADR-006 and ADR-011 govern write-gate mechanics, not source legality.

### Constraints

- Do not accept, endorse, or enforce a catalog legal policy in this draft.
- Do not make legal findings.
- Do not change CI to allow or deny a source.
- Proprietary CMO `*.db3` files remain uncommitted under existing engineering practice; that practice is not re-decided here.

### Requirements

- Keep the problem visible.
- Keep the decision with drg and counsel.
- Keep agents from citing this placeholder as authority.

## Decision

**No decision.** Status is **Proposed — NEEDS_OWNER + legal counsel**.

Open questions for that later decision (not answered here):

1. Which sources may feed the shipped catalog?
2. What provenance must be recorded?
3. What should CI check?

Until those answers exist, agents must not cite ADR-039 as permission or as a ban.

## Alternatives Considered

Not evaluated. Choosing among policy alternatives would be a legal/owner decision this placeholder refuses to make.

## Consequences

### Positive

- The catalog-source question has a numbered home.
- ADR-013 is no longer the wrong citation for a policy it does not contain.

### Negative

- The operational conflict remains until counsel and drg decide.

### Neutral

- Catalog write-gate mechanics stay in ADR-006 and ADR-011.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Agents treat this placeholder as policy | Medium | High | Status line and Decision: no decision |
| ADR-013 is silently rewritten as catalog law | Medium | High | ADR-013 stays Proposed; this file does not amend its legal stance |

## Performance Implications

None.

## Migration Plan

None until drg and legal counsel decide. A later docs-only PR may replace this placeholder with an accepted policy. That PR is out of Stage 1B scope.

**Rollback plan**: Delete or keep the placeholder. No runtime change.

## Validation Criteria

- [ ] Status remains **Proposed — NEEDS_OWNER + legal counsel**.
- [ ] The file contains no accept/reject of a catalog source.
- [ ] ADR-013 remains Proposed.

## GDD Requirements Addressed

Foundational — no GDD requirement. Records an unresolved catalog-governance question.

## Related

- [ADR-013](adr-013-cmo-scenario-import-policy.md) — scenario import only; still Proposed
- [ADR-006](adr-006-data-layer-boundary.md)
- [ADR-011](adr-011-platform-editor-excel-roundtrip.md)
- [ADR-030](adr-030-ai-host-boundary.md)
