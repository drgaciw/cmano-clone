# Propose-lane AI authoring pipeline (`mission_plan_suggest --provider fake`)

> **Scope.** The host-side logic that runs when the Mission Editor CLI calls
> `mission_plan_suggest --provider fake`: `AuthoringProposePipeline` (DRG-740) behind the
> out-of-process AI host (DRG-747 verb / DRG-772 + **[ADR-030](../architecture/adr-030-ai-host-boundary.md)**
> boundary). **Fake / scripted model drafts only** — provider, model, and budget are
> owner-TBD and no paid provider is opened. The pipeline **proposes a validated draft + op
> diff and never applies**; apply stays a separate, human-driven mission verb. Transparency
> labeling follows **[ADR-015](../architecture/adr-015-agent-authored-scenario-transparency.md)**.
> The CLI-surface/IPC side is [mission-editor-cli.md](mission-editor-cli.md); the
> keyword-only default path (`mission_plan_suggest` with no `--provider`) is the in-process
> stub in [scenario-ai-authoring-and-adjudication.md](scenario-ai-authoring-and-adjudication.md)
> and is **not** this pipeline.

## Where it runs

```
mission_plan_suggest --provider fake            (CLI, in-process)
  └─ MissionPlanSuggestCommand.RunProviderFake
       └─ AiHostProcessClient  ──(spawn dotnet Ai.Host.dll mission_plan_suggest; stdin JSON)──▶
            AiHostCliRunner → MissionPlanSuggestHostHandler.Execute        (ProjectAegis.Ai.Host)
              ├─ LoadDraftAndRequest  (fixture / script → AuthoringProposeRequest + AuthoringModelDraft)
              ├─ AuthoringProposePipeline.Propose(request, draft)          ← this document
              └─ serialize camelCase JSON envelope → stdout → CLI
```

The host transport (process spawn, stdin/stdout JSON frame, `AI_HOST_*` client errors,
timeout, DLL/`dotnet` resolution) is documented with the CLI reference; the
default keyword path **stays in-process and never spawns the host**. The source is
[`AuthoringProposePipeline.cs`](../../src/ProjectAegis.Ai.Host/Authoring/AuthoringProposePipeline.cs)
and [`MissionPlanSuggestHostHandler.cs`](../../src/ProjectAegis.Ai.Host/Cli/MissionPlanSuggestHostHandler.cs).

## Inputs

The handler builds the pipeline inputs from one of two mutually exclusive sources
(`MissionPlanSuggestHostHandler.LoadDraftAndRequest`):

| Mode | Flag | Draft source | Request fields |
|------|------|--------------|----------------|
| Fixture | `--fixture <caseId>` | `provider-script.json` in the case dir | from `case.json` (`openScenario`: `currentEditVersion`, `allowedUnitIds`, `allowedTargetIds`, `supportedMissionTypes`, `dbRef`) + `request.json` (`brief`, `idempotencyKey`, `expectedEditVersion`); CLI flags override when supplied. |
| Script | `--script <provider-script.json>` | the given file | CLI flags only; **requires `--expected-edit-version` and `--current-edit-version`**; idempotency key defaults to `cli-script-<fnv1a32(intent)>`. |

Fixture cases are resolved under `tests/ai-fixtures/authoring/<caseId>/` (also the test
output `ai-fixtures/authoring` and any `AdditionalFixtureRoots` the CLI passes). A missing
case dir or `provider-script.json` is `NOT_FOUND`; malformed JSON, a non-object script root,
or missing version flags in `--script` mode is `INVALID_SCRIPT`.

`provider-script.json` parses (`AuthoringModelDraftParser`) into an `AuthoringModelDraft`:

| Field | Meaning |
|-------|---------|
| `scriptedStatus` | `"Ok"` default; `"ClarificationNeeded"` short-circuits to an `AMBIGUOUS_REQUEST` diagnostic. |
| `clarificationPrompt` | message used for the clarification diagnostic. |
| `forbiddenInOutput[]` | untrusted fragments that must not appear in the serialized draft (leak guard). |
| `proposedOperations[]` | `{ op, missionId, assignedUnitIds[], targetIds[], waypoints[{lat,lon}], role }`. |

## Validation ladder (`AuthoringProposePipeline.Propose`)

Gates run top-to-bottom; the **first** failing gate returns and sets the outcome class.
Nothing is applied to a real scenario — operations are replayed into a throwaway
`ScenarioDocumentEditor.CreateNew(dbRef, seed: 42, "ai-propose")` purely to produce and
validate the draft document.

| # | Gate | Outcome | Diagnostic code |
|---|------|---------|-----------------|
| 1 | Idempotency key already accepted (seeded from `PriorAcceptedIdempotencyKeys`) | `IdempotentNoOp` | `DUPLICATE_IDEMPOTENCY_KEY` |
| 2 | `ScenarioEditVersionGuard.TryCheck(expected, current)` mismatch | `Conflict` | `ScenarioEditVersionGuard.ConflictCode` |
| 3 | `scriptedStatus == "ClarificationNeeded"` | `Diagnostics` | `AMBIGUOUS_REQUEST` |
| 4 | Per-op id/role checks (see below) | `Diagnostics` | `UNKNOWN_UNIT_ID` / `UNKNOWN_TARGET_ID` / `UNSUPPORTED_ROLE` |
| 5 | No proposed operations | `Diagnostics` | `AMBIGUOUS_REQUEST` |
| 6 | Op type not applicable to the editor | `Diagnostics` | `APPLY_FAILED` |
| 7 | Serialized draft contains a `forbiddenInOutput` fragment | `Diagnostics` | `UNTRUSTED_INSTRUCTION_LEAK` |
| 8 | Scenario validation engine returns `Error`-severity findings | `Diagnostics` | each finding's own `Code` (+ `ValidationReport`) |
| — | all gates pass | `ValidDraft` | — |

Gate 4 details: each `assignedUnitIds` entry must be in `AllowedUnitIds`; each `targetIds`
entry in `AllowedTargetIds`; the inferred mission type (`AddPatrolMission`→Patrol,
`AddStrikeMission`→Strike, `AddSupportMission`→Support, `AddFerryMission`→Ferry) must be in
`SupportedMissionTypes` when that set is non-empty, and must match the unit's
`UnitCapabilities` (by mission type or role) when capabilities are supplied.

On `ValidDraft` the pipeline records the idempotency key, stamps one provenance tag
(`ai-propose` / source `ai` / agent `authoring-propose-v1` / evidence = brief truncated to
80 chars), sets `TransparencyLabel = "agent-assisted"` (ADR-015), and leaves
`SubmitAllowedWithoutHuman = false`.

## Outcome classes

`AuthoringOutcomeClass` = `ValidDraft` | `Diagnostics` | `Conflict` | `IdempotentNoOp`. Only
`ValidDraft` carries a `DraftDocument`, `Missions`, provenance tags, and a transparency
label; the failure classes carry `Diagnostics` (and a `ValidationReport` for gate 8) and an
empty draft.

## Supported operations and apply mapping

`ApplyOp` handles `AddPatrolMission`, `AddStrikeMission`, and `AddSupportMission`
(a support op with fewer than 3 waypoints is given a default 3-waypoint station). Any other
`op` — **including `AddFerryMission`**, which the mission-type/apply-verb maps still name — is
not applied and fails gate 6 with `APPLY_FAILED`. The op diff advertises the apply verb a
human would run next:

| `op` | `applyVerb` |
|------|-------------|
| `AddPatrolMission` | `mission_add_patrol` |
| `AddStrikeMission` | `mission_add_strike` |
| `AddSupportMission` | `mission_add_support` |
| `AddFerryMission` | `mission_add_ferry` |
| (other) | `mission_update_patrol` |

## Result envelope

`MissionPlanSuggestHostHandler` builds a camelCase JSON envelope (its own
`Dictionary<string, object?>` serialized with the handler's private `CamelOptions`, the same
MCP-tool-result convention as the CLI's `McpToolResult` helper but **not** routed through it)
and returns it as `AiHostIpcResponse.PayloadJson`; `MissionPlanSuggestCommand.RunProviderFake`
prints that frame verbatim (`output.WriteLine(response.PayloadJson)`). Fields: `ok` (`true` only on `ValidDraft`), `mode` (`"provider"`),
`provider` (`"fake"`), `intent`, `scriptSource` (`fixture:<id>` or `script:<path>`),
`outcomeClass`, `conflictCode`, `diagnostics[]` (`{ code, message }`), `missions[]`,
`proposedOperationsDiff[]` (`action:"propose"`, `op`, `missionId`, `assignedUnitIds`,
`targetIds`, `waypoints`, `role`, `applyVerb`), `draftDocument`, `validationPassed`,
`provenanceTags[]`, `transparencyLabel`, `submitAllowedWithoutHuman` (always `false`), and
`apply:false` + an `applyNote`. A `Conflict` instead returns a
`{ ok:false, code, message, details }` error.

Exit code (the frame `ExitCode` the CLI returns):

| Code | Case |
|------|------|
| `0` | `ValidDraft` |
| `1` | `MISSING_INTENT`, `NOT_FOUND`, `INVALID_SCRIPT`, or any non-`ValidDraft` outcome (`Diagnostics` / `IdempotentNoOp`) |
| `3` | edit-version `Conflict` (`ScenarioEditVersionGuard.ConflictCode`) |

## Safety invariants

- **Fake only.** The handler touches a disposable `FakeChatClient` with a scripted success
  response so the path is provably offline; no provider SDK or network egress (ADR-030).
- **Never applies.** A `ValidDraft` is a proposal + op diff against a throwaway editor;
  `SubmitAllowedWithoutHuman` is always `false` and the envelope repeats the apply note.
- **Untrusted-text guard.** `forbiddenInOutput` fragments found in the serialized draft fail
  closed as `UNTRUSTED_INSTRUCTION_LEAK` (prompt-injection defense).
- **Stale-revision guard.** Edit-version mismatch refuses with `Conflict` / exit `3`; re-pin
  `--expected-edit-version` to the open scenario before proposing again.
- **Idempotency.** Keys seeded via `PriorAcceptedIdempotencyKeys` and accepted drafts are
  tracked per pipeline instance (`AuthoringIdempotencyStore`); a repeat is an
  `IdempotentNoOp`. The CLI builds a fresh pipeline per call and does not forward prior
  keys, so this primarily guards fixture/in-session retries, not separate CLI invocations.
- The Data-layer keyword stub (`AiAuthoringServices`) is unchanged and remains the fallback
  outside the host.

## Example

```bash
# Proposal + op diff via the out-of-process host (fake provider; never applies)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  mission_plan_suggest --intent "Blue patrol u1" --provider fake --fixture valid-draft
```

## Fixtures and tests

Fixtures live in `tests/ai-fixtures/authoring/` (`manifest.json` + one dir per case).
`AuthoringProposePipelineFixtureTests` (`src/ProjectAegis.Ai.Host.Tests/Authoring/`) pins
one `[TestCase]` per fixture plus two `[Test]` methods (idempotent retry, keyword-stub
baseline unchanged):

| Fixture case | Expected outcome |
|--------------|------------------|
| `valid-draft` | `ValidDraft` |
| `unknown-ids` | `Diagnostics` (`UNKNOWN_UNIT_ID` / `UNKNOWN_TARGET_ID`) |
| `ambiguous-request` | `Diagnostics` (`AMBIGUOUS_REQUEST`) |
| `unsupported-role` | `Diagnostics` (`UNSUPPORTED_ROLE`) |
| `duplicate-op` | `IdempotentNoOp` (pre-seeds `PriorAcceptedIdempotencyKeys`) |
| `stale-revision` | `Conflict` |
| `embedded-instructions` | `Diagnostics` (`UNTRUSTED_INSTRUCTION_LEAK`) |

## See also

| Topic | Doc |
|-------|-----|
| CLI surface + AI host IPC transport | [mission-editor-cli.md](mission-editor-cli.md) |
| In-process keyword stub + umpire workspace | [scenario-ai-authoring-and-adjudication.md](scenario-ai-authoring-and-adjudication.md) |
| AI contract DTOs / evidence model | [ai-evidence-contracts.md](ai-evidence-contracts.md) |
| AI host boundary (assemblies, egress, envelope) | [`adr-030-ai-host-boundary.md`](../architecture/adr-030-ai-host-boundary.md) |
| Agent-authored transparency labeling | [`adr-015-agent-authored-scenario-transparency.md`](../architecture/adr-015-agent-authored-scenario-transparency.md) |

## Verify against source

- `src/ProjectAegis.Ai.Host/Authoring/AuthoringProposePipeline.cs` — the validation ladder, outcome classes, provenance/transparency, idempotency.
- `src/ProjectAegis.Ai.Host/Cli/MissionPlanSuggestHostHandler.cs` — input loading, op diff, result envelope, exit codes.
- `src/ProjectAegis.Ai.Host/Authoring/` — `AuthoringProposeRequest`, `AuthoringModelDraft`, `AuthoringModelDraftParser`, `AuthoringOutcomeClass`, `AuthoringTransparencyLabel`, `AuthoringIdempotencyStore`.
- `src/ProjectAegis.Ai.Host.Tests/Authoring/AuthoringProposePipelineFixtureTests.cs` + `tests/ai-fixtures/authoring/`.
