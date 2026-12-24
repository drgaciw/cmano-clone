# ADR-035: CLI Command Registry and Shared-File Splits

## Status

**Proposed** — 2026-12-24. Pending drg's review and merge. This ADR authorizes no source edit. Implementation waits on acceptance and on the usual Surface / impact rules.

## Date

2026-12-24

## Last Verified

2026-12-24 against `main` `3fec2823a0433a88b5195b18d598e23b5f0c49ee`. `MissionEditor.Cli/Program.cs` still has a 60-case switch. About 49 `*Command*.cs` files already sit beside it. `ScenarioDocumentEditor.cs` is still one sealed class. This docs PR edits no symbols.

## Decision Makers

Owner / Technical Director (drg amtd). Drafted for Stage 1B from the 2026-12-24 HOTL review. Acceptance is **NEEDS_OWNER**.

## Summary

Two shared files serialize CLI and scenario-authoring work: `MissionEditor.Cli/Program.cs` and `ScenarioDocumentEditor.cs`. ADR-033 left both for "later". This ADR proposes one module per CLI command, generated usage text and MCP manifest, a subject split of `ScenarioDocumentEditor` behind the same public class, and central package versions. ADR-009's validator registry is the model.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS client + .NET 11 headless |
| **Domain** | Core / tooling structure |
| **Knowledge Risk** | LOW |
| **References Consulted** | ADR-009, ADR-010, ADR-017, ADR-033; HOTL review 2026-12-24 §3; PR #941 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Existing CLI tests plus a contract test that every registered command appears in usage and `mcp-tools.json` |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-009 (registry pattern), ADR-010 (commands are the UI/CLI/MCP contract), ADR-017 (one shared editor core) |
| **Enables** | Parallel CLI command work; later ScenarioDocumentEditor split |
| **Blocks** | New CLI commands that land only as another `Program.cs` case, once this ADR is Accepted |
| **Ordering Note** | Command registry first. ScenarioDocumentEditor split second. ADR-033's "later" files point here |

## Context

### Problem Statement

A new Mission Editor CLI command usually edits `Program.cs` (switch, wrappers, hand-kept usage), `tools/mission-editor/mcp-tools.json`, and a hard-coded list in `McpToolsManifestTests`. Two tasks that add commands collide. PR #941 left CLI wiring out because another task owned those files. `ScenarioDocumentEditor` covers events, missions, ORBAT, swarm, reference points, timeline, sides, undo, and saving in one class; 23 CLI files use it.

### Current State

- `Program.cs`: one switch with 60 cases, wrappers, usage text.
- Most commands already live in their own files; the collision is registration, not the command bodies.
- Package versions (NUnit, adapter, test SDK) are repeated per project. There is no `Directory.Packages.props`.
- ADR-033 ranks these files and does not split them.

### Constraints

- Behavior-preserving registration. Same command names, same MCP tool names, same scenario schema.
- `CatalogWriteGate` stays extend-only and is not split here.
- `DelegationBridge.Tick` stays untouched.
- No new assembly is required for the registry.

### Requirements

- One module per CLI command.
- Usage text and the MCP manifest generated from the registry.
- `ScenarioDocumentEditor` split by subject behind the same public class.
- Central package versions.

## Decision

1. **Command registry.** Introduce a CLI command registry keyed by command name. Each command is one module that declares its name, usage line, MCP tool metadata, and handler. `Program.cs` becomes a dispatcher over the registry. Hand-kept usage text and the hard-coded MCP test list are generated from the same registry.
2. **New commands register; they do not add a `Program.cs` case.** After acceptance, a new command that only edits `Program.cs` is incomplete.
3. **ScenarioDocumentEditor split (second part).** Split by subject behind the existing public class so the 23 CLI callers keep one type. Subjects: events, missions, ORBAT, swarm, reference points, timeline, sides, undo, save. No behavior change.
4. **Central package versions.** Add `Directory.Packages.props` (or the repo's equivalent central pin) so NUnit, the adapter, and the test SDK are not copied per project. This is a later implementation PR, not this docs draft.
5. **ADR-009 is the model.** Stable keys, ordinal iteration, one registry, contract tests.

ADR-033 S1–S8 and C1–C7 stay in ADR-033. This ADR does not split `SimulationSession` or `CatalogWriteGate`.

## Alternatives Considered

### Alternative 1: Keep the Program.cs switch and serialize CLI work

- **Rejection Reason**: Already caused #941 to drop CLI wiring.

### Alternative 2: Split ScenarioDocumentEditor in ADR-033

- **Rejection Reason**: ADR-033 scoped SimulationSession partials and namespace cycles. These files were explicitly later.

### Alternative 3: Generate only mcp-tools.json, leave the switch

- **Rejection Reason**: The switch and usage text remain a shared-file collision.

## Consequences

### Positive

- Two agents can add commands without sharing `Program.cs`.
- Manifest, usage, and tests cannot drift from the registry.

### Negative

- First registry PR touches the current shared files once, under owner review.
- Generated usage must stay deterministic (ordinal command order).

### Neutral

- Command behavior is unchanged.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|-----------|
| Registry PR itself collides with in-flight CLI work | Medium | Medium | ADR-040 pre-dispatch Surface deconfliction |
| Generated MCP names diverge from shipped tools | Low | High | Contract test: registry ↔ `mcp-tools.json` ↔ usage |
| ScenarioDocumentEditor split changes undo/save | Medium | High | Characterization tests; same public class |

## Performance Implications

None expected. Dispatch stays in-process.

## Migration Plan

1. Accept this ADR (owner).
2. Land the command registry and generated manifest/usage.
3. Point new command PRs at the registry.
4. Split `ScenarioDocumentEditor` by subject.
5. Centralize package versions.

**Rollback plan**: Revert the registry PR. Command files already exist independently.

## Validation Criteria

- [ ] Every current command is in the registry.
- [ ] Usage text and `mcp-tools.json` are generated or checked against the registry.
- [ ] A new command PR does not need a `Program.cs` case edit.
- [ ] ScenarioDocumentEditor public API unchanged after the subject split.

## GDD Requirements Addressed

| GDD Document | System | Requirement | How This ADR Satisfies It |
|-------------|--------|-------------|--------------------------|
| `design/gdd/agentic-mission-editor.md` | Mission Editor | Same commands for CLI, MCP, and UI | One registry feeds CLI usage and MCP tools |

## Related

- [ADR-009](adr-009-combat-domain-validators.md)
- [ADR-010](adr-010-headless-first-command-driven-ui.md)
- [ADR-017](adr-017-editor-topology-client-vs-scenario-lab.md)
- [ADR-033](adr-033-large-file-split-and-delegation-namespace-cycles.md)
- [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md)
- [ADR-040](adr-040-decision-conflict-management-and-wave-parallelization.md)
