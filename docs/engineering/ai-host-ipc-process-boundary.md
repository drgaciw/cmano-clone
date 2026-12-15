# AI host IPC process boundary — `MissionEditor.Cli` → `ProjectAegis.Ai.Host`

> **ADR:** this is the process transport mandated by
> [`adr-030-ai-host-boundary.md`](../architecture/adr-030-ai-host-boundary.md) (Accepted 2026-11-15) —
> *"thin CLI verbs calling a separate `Ai.Host`"*, so provider SDKs and credentials never couple to
> the authoring CLI. It closes the temporary in-process edge recorded in
> [`waiver-mission-editor-cli-ai-host-2026-11-16.md`](../architecture/waivers/waiver-mission-editor-cli-ai-host-2026-11-16.md)
> (**Exited** by DRG-772). The DTOs that cross it are frozen in
> [ai-evidence-contracts.md](ai-evidence-contracts.md). The CLI verbs that drive it are in
> [mission-editor-cli.md](mission-editor-cli.md).

`ProjectAegis.Ai.Host` is a standalone `net11.0` **executable**. It is the only assembly allowed to
reference `Microsoft.Extensions.AI` (ADR-030 §1). `ProjectAegis.MissionEditor.Cli` must **not**
reference it in-process; instead the CLI spawns the host as a child `dotnet` process and talks to it
over **stdin/stdout JSON** using the zero-dependency DTOs in `ProjectAegis.Ai.Contracts`. One process
invocation handles exactly one verb (DRG-772).

---

## Why a separate process?

The separate host keeps the AI library out of the CLI and its Unity build path. The CLI references the shared wire contracts and communicates with the host over standard input and output. The host is not part of the simulation tick. See [ADR-010](../architecture/adr-010-headless-first-command-driven-ui.md) for the presentation boundary and [ADR-001](../architecture/adr-001-sim-assembly-boundary.md) for the adapter boundary.

## Topology

```
mission_plan_suggest --provider fake        aar_explain --enabled true
   │  (MissionEditor.Cli)                       │  (MissionEditor.Cli)
   ▼                                            ▼
MissionPlanSuggestCommand.RunProviderFake   AarExplainCommand.RunAsync
   └──────────────┬─────────────────────────────┘
                  ▼
   AiHostProcessClient.InvokeAsync(verb, request)      ← MissionEditor.Cli
     • ResolveHostDllPath() + ResolveDotnetPath()
     • Process.Start: dotnet ProjectAegis.Ai.Host.dll <verb>
     • write request JSON to stdin, close stdin
     • read last non-empty stdout line, 30 s timeout
                  │  stdin: request JSON        ▲ stdout: one-line response frame
                  ▼                             │
   Program.Main → AiHostCliRunner.RunAsync(args, Console.In/Out/Error)   ← Ai.Host (child process)
     switch (args[0]):
       aar_explain          → AarExplainHostHandler.ExecuteAsync
       mission_plan_suggest → MissionPlanSuggestHostHandler.Execute
     (FakeChatClient / scripted only — never a paid provider)
```

## Components

| Role | Type / file | Assembly |
|------|-------------|----------|
| CLI verb (AAR) | [`AarExplainCommand`](../../src/ProjectAegis.MissionEditor.Cli/AarExplainCommand.cs) | `MissionEditor.Cli` |
| CLI verb (authoring) | [`MissionPlanSuggestCommand.RunProviderFake`](../../src/ProjectAegis.MissionEditor.Cli/MissionPlanSuggestCommand.cs) | `MissionEditor.Cli` |
| IPC client | [`AiHostProcessClient`](../../src/ProjectAegis.MissionEditor.Cli/AiHostProcessClient.cs) (`.Default` is stateless) | `MissionEditor.Cli` |
| Wire DTOs & verb names | [`AiHostIpcContracts.cs`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs) (`AiHostIpcVerbs`, `AiHostAarExplainRequest`, `AiHostMissionPlanSuggestRequest`, `AiHostIpcResponse`) | `Ai.Contracts` |
| Host entry point | [`Program.Main`](../../src/ProjectAegis.Ai.Host/Program.cs) → [`AiHostCliRunner.RunAsync`](../../src/ProjectAegis.Ai.Host/Cli/AiHostCliRunner.cs) | `Ai.Host` |
| Host handlers | [`AarExplainHostHandler`](../../src/ProjectAegis.Ai.Host/Cli/AarExplainHostHandler.cs), [`MissionPlanSuggestHostHandler`](../../src/ProjectAegis.Ai.Host/Cli/MissionPlanSuggestHostHandler.cs) | `Ai.Host` |
| Boundary enforcement | [`AiHostProcessBoundaryTests`](../../src/ProjectAegis.MissionEditor.Cli.Tests/AiHostProcessBoundaryTests.cs), `CsprojReferenceGraphPinTests` | tests |

## Verbs

Defined in `AiHostIpcVerbs`:

| Verb | Request DTO | Handler | Purpose |
|------|-------------|---------|---------|
| `aar_explain` | `AiHostAarExplainRequest` | `AarExplainHostHandler` | Opt-in after-action explain over exported JSONL evidence (DRG-744). Off unless `Enabled`. |
| `mission_plan_suggest` | `AiHostMissionPlanSuggestRequest` | `MissionPlanSuggestHostHandler` | Opt-in `--provider fake` authoring proposal + op diff (DRG-747). Never applies. |

> `mission_plan_suggest` **without** `--provider` stays a pure keyword stub in-process
> (`MissionPlanSuggestCommand.Run`) and never crosses the boundary.

### Request & response DTOs (field-level)

All three records live in [`AiHostIpcContracts.cs`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs)
(zero-dependency `Ai.Contracts`). On the wire they serialize as PascalCase JSON and the host reads them
case-insensitively (`PropertyNameCaseInsensitive = true`); the **declaration order below is the record
order** that the CLI populates them in. `string?` / `int?` / list fields are optional (omitted ⇒
`null`). Each row names the CLI flag the client reads the value from (see
[`Program.cs`](../../src/ProjectAegis.MissionEditor.Cli/Program.cs) `RunMissionPlanSuggest` and
[`AarExplainCommand`](../../src/ProjectAegis.MissionEditor.Cli/AarExplainCommand.cs)).

**`AiHostAarExplainRequest`** (verb `aar_explain`):

| # | Field | Type | CLI source | Notes |
|---|-------|------|-----------|-------|
| 1 | `EvidencePath` | `string?` | `--evidence` | Path to the exported JSONL evidence file (client rejects a missing/absent file before spawning the host). |
| 2 | `Enabled` | `bool` | `--enabled` | `false` ⇒ the host short-circuits before touching the fake client. |
| 3 | `ArtifactRoot` | `string?` | `--artifact-root` | When set, the host publishes the artifact envelope under this directory. |
| 4 | `ScriptPath` | `string?` | `--script` | Scripted assistant text (offline); absent ⇒ default fake client. |

**`AiHostMissionPlanSuggestRequest`** (verb `mission_plan_suggest --provider fake`):

| # | Field | Type | CLI source | Notes |
|---|-------|------|-----------|-------|
| 1 | `Intent` | `string` | `--intent` | Required natural-language intent. |
| 2 | `FixtureCaseId` | `string?` | `--fixture` | Fixture-case mode; resolves `provider-script.json` under an authoring fixture root. |
| 3 | `ScriptPath` | `string?` | `--script` | Provider-script mode; also requires both edit-version pins below. |
| 4 | `ExpectedEditVersion` | `int?` | `--expected-edit-version` | Scenario revision the draft targets; a stale value yields `CONFLICT` (exit `3`). |
| 5 | `CurrentEditVersion` | `int?` | `--current-edit-version` | The open scenario's current `metadata.editVersion`. |
| 6 | `AllowedUnitIds` | `IReadOnlyList<string>?` | `--allowed-unit` (repeatable) | Allow-list for unit references in the draft. |
| 7 | `AllowedTargetIds` | `IReadOnlyList<string>?` | `--allowed-target` (repeatable) | Allow-list for target references. |
| 8 | `SupportedMissionTypes` | `IReadOnlyList<string>?` | `--supported-mission-type` (repeatable) | Mission types the draft may emit. |
| 9 | `IdempotencyKey` | `string?` | `--idempotency-key` | Optional dedupe key; `MissionPlanSuggestCommand.DefaultScriptIdempotencyKey(intent)` (`cli-script-<fnv1a32(intent)>`) is the fallback for script mode. |
| 10 | `DbRef` | `string?` | `--db-ref` | Catalog/scenario DB reference. |
| 11 | `AdditionalFixtureRoots` | `IReadOnlyList<string>?` | *(CLI-internal, not a flag)* | The client appends its co-located `ai-fixtures/authoring/` directory when present so fixtures resolve next to the built CLI. |

#### Fixture-case input contract (`--fixture <caseId>`)

In **fixture mode** (`--fixture <caseId>`) the host resolves the case directory under
`tests/ai-fixtures/authoring/<caseId>/` (walking up from both the host/CLI base directory and the
current directory; a directory only matches if it contains `provider-script.json`) and reads **three**
files. A fourth, `expected.json`, is a Host.Tests golden assertion and is **not** read by the handler:

| File | Read by handler | Supplies |
|------|-----------------|----------|
| `provider-script.json` | yes — required | the fake/scripted model draft (`AuthoringModelDraft`); never a live provider. If absent, the case directory is not recognized ⇒ `NOT_FOUND`. |
| `case.json` | yes | the `openScenario` pin: `currentEditVersion`, `dbRef`, `allowedUnitIds`, `allowedTargetIds`, `supportedMissionTypes`. |
| `request.json` | yes | `brief`, `idempotencyKey`, `expectedEditVersion`. |
| `expected.json` | no | golden outcome shape (valid draft / diagnostics / conflict) for tests only. |

A missing `case.json` or `request.json` also surfaces as `NOT_FOUND`. The `AuthoringProposeRequest` the
handler builds resolves each field by **first-non-null precedence** (`MissionPlanSuggestHostHandler.LoadDraftAndRequest`):

| Propose field | Precedence (first non-null wins) |
|---------------|----------------------------------|
| `Brief` | `request.json.brief` → `--intent` |
| `ExpectedEditVersion` | `--expected-edit-version` → `request.json.expectedEditVersion` |
| `CurrentEditVersion` | `--current-edit-version` → `case.json.openScenario.currentEditVersion` |
| `IdempotencyKey` | `--idempotency-key` → `request.json.idempotencyKey` → `<caseId>` |
| `AllowedUnitIds` / `AllowedTargetIds` / `SupportedMissionTypes` | the repeatable CLI flag when non-empty → the matching `case.json.openScenario` array → empty |
| `DbRef` | `--db-ref` → `case.json.openScenario.dbRef` → `baltic_patrol` |

Because the edit-version pins are sourced from the fixture files, `--fixture` mode does **not** require
`--expected-edit-version` / `--current-edit-version` on the command line. `--script` mode has no fixture
files and therefore **requires both pins** (omitting either yields `INVALID_SCRIPT`). File roles are also
summarized in [`tests/ai-fixtures/authoring/README.md`](../../tests/ai-fixtures/authoring/README.md).

**`AiHostIpcResponse`** (both verbs, stdout frame):

| # | Field | Type | Notes |
|---|-------|------|-------|
| 1 | `ExitCode` | `int` | The handler's semantic exit code, surfaced as the CLI exit (see [Error & exit-code model](#error--exit-code-model)). |
| 2 | `PayloadJson` | `string` | Escaped inner camelCase JSON (`{ "ok": … }`); the client writes it to its own stdout. |

### Response payloads (`PayloadJson`, per verb)

`PayloadJson` is the inner **camelCase** JSON object the client re-emits verbatim on its own stdout — it
is what an MCP/CLI consumer actually parses. Every payload carries `ok` (`bool`). A **handler error**
collapses to `{ "ok": false, "code", "message" }` (plus a `details` object on `CONFLICT` only — see
[Handler error codes](#error--exit-code-model)); a **structured result** carries the verb-specific
fields below. Note `ok: false` is *not* always an error frame: `mission_plan_suggest` returns a full
structured payload with `ok: false` when a draft is rejected (`outcomeClass` names why), which is
distinct from the `{ ok, code, message }` error shape.

**`aar_explain` structured result** ([`AarExplainHostHandler`](../../src/ProjectAegis.Ai.Host/Cli/AarExplainHostHandler.cs), `ExitCode 0`):

| Field | Type | Notes |
|-------|------|-------|
| `ok` | `bool` | Always `true` on the structured lane (for **any** `status`). |
| `verb` | `string` | `"aar_explain"`. |
| `enabled` | `bool` | Echoes the request `Enabled`. |
| `status` | `string` | `GenerationStatus` name (`Succeeded`, `TimedOut`, `RejectedCitation`, …). |
| `promptVersion` / `providerId` / `modelId` | `string` | Prompt version + the `fake` provider / model id. |
| `skipReason` | `string?` | Non-null when the pipeline short-circuited (e.g. `Enabled: false`). |
| `deterministicReport` | object | `missionOutcome`, `decisionCount`, `policyDenialCount`, `engagementCount`, `controllerChangeCount`, `objectivesRatio`, `allowedEvidenceIds[]` — the grounded facts the draft may cite. |
| `modelDraft` | object \| `null` | `summary`, `outcomes[]`, `uncertainties[]`, `citations[]` (exported evidence IDs only); `null` when no draft was produced. |
| `envelopePublished` | `bool` | `true` when `--artifact-root` was set and the envelope was written. |
| `exitCodeNotes` | `string` | Human-readable exit-code reminder. |

**`mission_plan_suggest --provider fake` structured result** ([`MissionPlanSuggestHostHandler`](../../src/ProjectAegis.Ai.Host/Cli/MissionPlanSuggestHostHandler.cs), `ExitCode 0` iff `outcomeClass == ValidDraft`, else `1`):

| Field | Type | Notes |
|-------|------|-------|
| `ok` | `bool` | `true` **iff** `outcomeClass == ValidDraft`. |
| `mode` / `provider` | `string` | `"provider"` / `"fake"`. |
| `intent` | `string` | Echoes the request `Intent`. |
| `scriptSource` | `string` | `"fixture:<caseId>"` or `"script:<path>"`. |
| `outcomeClass` | `string` | `ValidDraft` \| `Diagnostics` \| `Conflict` \| `IdempotentNoOp`. |
| `conflictCode` | `string?` | Set on the conflict lane; else `null`. |
| `diagnostics` | `[{code,message}]` | Validation / authoring findings (why a non-`ValidDraft` draft was rejected). |
| `missions` | `string[]` | Mission IDs in the validated draft. |
| `proposedOperationsDiff` | `[{…}]` | Per op: `action:"propose"`, `op`, `missionId`, `assignedUnitIds`, `targetIds`, `waypoints:[{lat,lon}]`, `role`, and `applyVerb` — the mission verb that *would* apply it (`mission_add_patrol` / `mission_add_strike` / `mission_add_ferry` / `mission_add_support`, else `mission_update_patrol`). |
| `draftDocument` | object \| `null` | The assembled `ScenarioDocumentDto` draft (never applied). |
| `validationPassed` | `bool?` | `ValidationReport.Passed`, or `null` when not validated. |
| `provenanceTags` | `[{tag,source,agentId,evidence}]` | AI-origin provenance tags on the draft. |
| `transparencyLabel` | `string?` | Human-facing AI-assist label. |
| `submitAllowedWithoutHuman` | `bool` | Always gated — this is a proposal; apply stays a separate human-pinned verb. |
| `apply` / `applyNote` | `bool` / `string` | `apply` is always `false`; `applyNote` names the apply path. |

---

## Wire protocol

1. **argv** — the child is launched as `dotnet ProjectAegis.Ai.Host.dll <verb>`; `args[0]` is the verb.
2. **Request** — the client serializes the request DTO to compact JSON (UTF-8, no BOM) and writes it to
   the child's **stdin**, then closes stdin. The host reads stdin to end. Property matching is
   case-insensitive on the host (`PropertyNameCaseInsensitive = true`).
3. **Response frame** — the host writes a single line of JSON to **stdout**: an `AiHostIpcResponse`
   `{"ExitCode":<int>,"PayloadJson":"<escaped inner JSON>"}`. `PayloadJson` is itself a camelCase
   object with at least `ok`, and on success the verb-specific result; on handler errors
   `{ "ok": false, "code", "message", "details"? }`. The client reads the **last non-empty stdout
   line** and surfaces `PayloadJson` on the CLI's own stdout, returning `ExitCode` as the CLI exit code.

So the semantic exit code travels **inside** the response frame (`AiHostIpcResponse.ExitCode`), while
the host *process* exits `0` whenever it produced a frame and `2` only for a framing failure (see below).

## CLI usage

```bash
# After-action explain (fake client; grounded draft cites exported evidence IDs only)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- aar_explain \
  --evidence tests/ai-fixtures/aar-explain/evidence.jsonl --enabled true \
  [--artifact-root out/] [--script draft.json]

# Authoring proposal from a fixture case (proposal + op diff only; apply stays a separate verb)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest \
  --intent "Blue patrol u1" --provider fake --fixture valid-draft

# Authoring proposal from a provider script (requires both edit-version pins)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest \
  --intent "Blue patrol u1" --provider fake --script draft.json \
  --expected-edit-version 3 --current-edit-version 3
```

The host executable must be **built** first (the client locates its DLL, below):

```bash
dotnet build src/ProjectAegis.Ai.Host/ProjectAegis.Ai.Host.csproj
```

## Binary & runtime resolution (`PATH` as the final fallback)

`AiHostProcessClient` locates the host DLL and the `dotnet` executable separately. It falls back
to `dotnet` on `PATH` if the earlier runtime probes fail. Use the overrides to pin both binaries in CI and the editor.

| Variable | Resolves | Fallback chain if unset |
|----------|----------|-------------------------|
| `AEGIS_AI_HOST_DLL` | `ProjectAegis.Ai.Host.dll` | co-located next to the CLI → `src/ProjectAegis.Ai.Host/bin/{Debug\|Release}/{tfm}/…` under any repo root (active config first, then the other, then `net11.0`) |
| `AEGIS_DOTNET_HOST` | the `dotnet` muxer | `DOTNET_HOST_PATH` → current process if it is `dotnet` → `DOTNET_ROOT/dotnet` → `~/.dotnet/dotnet` → bare `dotnet` |

A constructor overload (`new AiHostProcessClient(hostDllPath, dotnetExecutablePath, timeout)`) sets the
same values explicitly; the default timeout is **30 s**.

## Error & exit-code model

**Client-side structured errors** (returned as `AiHostIpcResponse(ExitCode: 1, …)` with
`{ "ok": false, "code", "message" }`):

| `code` | Cause |
|--------|-------|
| `AI_HOST_UNAVAILABLE` | Host DLL not found, or the process failed to start. *Fix: build `Ai.Host` or set `AEGIS_AI_HOST_DLL`.* |
| `AI_HOST_TIMEOUT` | No response within the timeout; the process tree is killed. |
| `AI_HOST_ERROR` | For a non-zero process exit the client includes stderr when available. For an empty or malformed frame the client generates its own message. |

**Host framing exits** (`AiHostCliRunner`, process exit code): `0` after a verb dispatched and a frame
was written (regardless of the handler's semantic result); `2` for a missing verb, empty stdin,
unknown verb, or invalid request JSON (plain-text reason on **stderr**, no stdout frame → the client
reports `AI_HOST_ERROR`).

**Handler semantic exits** (carried in `AiHostIpcResponse.ExitCode`, surfaced as the CLI exit):
`0` structured result (any generation status, including failure lanes) · `1` usage / missing evidence
/ parse / not-found · `3` edit-version conflict (`CONFLICT`, `ScenarioEditVersionGuard.ConflictCode`)
for `mission_plan_suggest` so a stale scenario revision is distinguishable from an ordinary error.

**Handler error `code` values** (returned inside `PayloadJson` as `{ "ok": false, "code", "message" }`):

| `code` | Verb | Exit | Cause |
|--------|------|------|-------|
| `MISSING_EVIDENCE` | `aar_explain` | `1` | No `--evidence` path supplied. |
| `EVIDENCE_PARSE` | `aar_explain` | `1` | Evidence JSONL failed to round-trip. |
| `MISSING_INTENT` | `mission_plan_suggest` | `1` | No `--intent` supplied. |
| `NOT_FOUND` | both | `1` | Evidence file / provider script / fixture case (or its `provider-script.json`) not found. |
| `INVALID_SCRIPT` | `mission_plan_suggest` | `1` | Script JSON unparseable, or a required authoring input is missing (neither `--fixture` nor `--script`, or `--script` without both edit-version pins). |
| `CONFLICT` | `mission_plan_suggest` | `3` | Stale `--expected-edit-version`. The only error payload with a `details` object (`mode`, `provider`, `outcomeClass`, `intent`, `expectedEditVersion`, `currentEditVersion`, `diagnostics`, and a re-pin `note`). |

## Constraints & invariants

- **Fake / scripted clients only.** Both handlers touch `FakeChatClient` or a scripted client; no live
  provider, no paid network, no credentials (ADR-030 §2; DRG-728 provider decision stays open).
- **No in-process coupling.** `MissionEditor.Cli` must not `ProjectReference` `Ai.Host` or reference
  `Microsoft.Extensions.AI`, and `Ai.Host` must never load into the CLI AppDomain — pinned by
  `AiHostProcessBoundaryTests` and `CsprojReferenceGraphPinTests` (DRG-772).
- **Proposal, never apply.** `mission_plan_suggest` yields a validated draft + op diff mapped to apply
  verbs (`mission_add_patrol` / `…`); applying is always a separate, edit-version-pinned mission verb.
- **Evidence text is untrusted** (ADR-030 §5): it is never executed; the authoring path stays free of
  `Process.Start` — this host is the one sanctioned process boundary.
- **Host dependencies:** `Ai.Contracts`, `Data`, `Delegation`, plus `Microsoft.Extensions.AI` and DI.
  The CLI depends only on `Ai.Contracts` for the wire DTOs.

The [host runner tests](../../src/ProjectAegis.Ai.Host.Tests/Cli/AiHostCliRunnerTests.cs) cover dispatch and reject malformed requests. The client boundary and project-reference tests listed above protect the separation between the two processes.

## Troubleshooting

| Symptom | Likely cause / fix |
|---------|--------------------|
| `{"ok":false,"code":"AI_HOST_UNAVAILABLE"}` | Host not built. `dotnet build src/ProjectAegis.Ai.Host/…`, or point `AEGIS_AI_HOST_DLL` at the built DLL. |
| `AI_HOST_ERROR` with `Unknown ProjectAegis.Ai.Host verb` | Verb string not in `AiHostIpcVerbs`; check the caller. |
| `AI_HOST_TIMEOUT` | Handler hung or a huge evidence file; raise the client timeout or shrink the input. |
| `CONFLICT` (exit `3`) on `mission_plan_suggest` | `--expected-edit-version` does not match the open scenario; re-pin to the current `metadata.editVersion`. |
| `NOT_FOUND` for a fixture | Case missing under `tests/ai-fixtures/authoring/<case>/`, or the case is missing one of `provider-script.json` / `case.json` / `request.json` (see [Fixture-case input contract](#fixture-case-input-contract---fixture-caseid)). |

A process exit code of `2` means the host rejected the invocation or request framing. Check that the caller supplied a supported verb and a single JSON object on standard input.

## See also

| Topic | Doc |
|-------|-----|
| Host boundary / egress / envelope decision | [adr-030-ai-host-boundary.md](../architecture/adr-030-ai-host-boundary.md) |
| Frozen wire DTOs (`Ai.Contracts`) | [ai-evidence-contracts.md](ai-evidence-contracts.md) |
| CLI verbs, flags, JSON/exit-code contract | [mission-editor-cli.md](mission-editor-cli.md) |
| In-process-edge waiver (Exited by DRG-772) | [waiver-mission-editor-cli-ai-host-2026-11-16.md](../architecture/waivers/waiver-mission-editor-cli-ai-host-2026-11-16.md) |
| AI feature roadmap (Wave 0 → slices) | [2026-11-12-dotnet-11-ai-feature-integration.md](../superpowers/plans/2026-11-12-dotnet-11-ai-feature-integration.md) |
| CLI project overview | [MissionEditor.Cli README](../../src/ProjectAegis.MissionEditor.Cli/README.md) |
| Authoring and adjudication overview | [scenario-ai-authoring-and-adjudication.md](scenario-ai-authoring-and-adjudication.md) |
