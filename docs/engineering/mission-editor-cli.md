# Mission Editor CLI & MCP tools — reference

Operational reference for the **headless Mission Editor** — the command surface in
[`src/ProjectAegis.MissionEditor.Cli`](../../src/ProjectAegis.MissionEditor.Cli) that
authors, validates, simulates, and publishes scenario documents, and that browses and
extends the catalog. Every verb runs without Unity (ADR-008 / ADR-010, *headless-first,
command-driven*) and is also registered as an **MCP tool** for the Unity-MCP host.

For a five-verb quickstart see [`tools/mission-editor/README.md`](../../tools/mission-editor/README.md).
This page is the full surface: conventions, the JSON/exit-code contract, the
optimistic-concurrency workflow, the complete verb list, and troubleshooting.

---

## How to invoke

Two equivalent entry points — the raw CLI and the PowerShell MCP wrapper:

```bash
# Raw CLI (repo root). Everything after `--` is passed to the tool.
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- <verb> [--flag value]...

# List all verbs and their usage (run with no args)
dotnet run --project src/ProjectAegis.MissionEditor.Cli
```

```powershell
# Generic MCP wrapper (used by mcp-tools.json): -Command <verb>, -ExtraArgs passthrough
.\tools\mission-editor\Invoke-MissionEditorMcp.ps1 -Command mission_plan_suggest -ExtraArgs --intent "patrol and strike baltic"
```

The wrapper simply `cd`s to the repo root and runs `dotnet run --project ... -- <verb> <ExtraArgs>`,
so exit codes and stdout are identical to the raw CLI.

---

## Conventions (apply to every verb)

### Output is a single JSON line

Tool results are serialized as one camelCase JSON object on **stdout** (see
[`McpToolResult`](../../src/ProjectAegis.MissionEditor.Cli/McpToolResult.cs)). Consumers
should parse the last stdout line.

- **Success:** the payload carries `ok: true` plus verb-specific fields.
- **Error:** `{ "ok": false, "code": "<CODE>", "message": "<human text>", "details": { ... } }`
  where `details` is present only when the verb has structured context to add.

Argument-validation failures (a missing required flag) are written to **stderr** as plain
text, not the JSON envelope, and return exit `1`.

### Exit codes

| Exit | Meaning |
|------|---------|
| `0`  | Success (`ok: true`), or a validation verb that passed / export allowed |
| `1`  | Usage error, not-found, or a blocking failure (validation findings, invalid input) |
| `3`  | **Edit-version conflict** — `code: "CONFLICT"` (optimistic-concurrency mismatch) |

Exit `3` is reserved specifically for the concurrency conflict path
(`ScenarioEditVersionGuard.ConflictCode`), so callers can distinguish "someone else
changed the file" from ordinary failures.

### Optimistic concurrency — `--edit-version`

Every **mutating** scenario verb requires `--edit-version N`
([TR-editor-004](../architecture/adr-008-mission-editor-validation-engine.md)). The value
must equal the scenario's current `metadata.editVersion`; if it does not, the mutation is
rejected with `code: "CONFLICT"` and exit `3`, and the error `details` report the
`currentEditVersion` and `fileHash` so the caller can re-read and retry.

Read-modify-write loop:

1. `scenario_create` (or any successful mutation) returns the new `editVersion` in its
   JSON payload.
2. Pass that value as `--edit-version` on the **next** mutation.
3. Each success bumps `editVersion` and returns the new value plus the new `fileHash`.

```jsonc
// mission_add_patrol success
{ "ok": true, "missionId": "patrol-1", "type": "Patrol", "editVersion": 2, "fileHash": "…" }

// mission_add_patrol with a stale --edit-version
{ "ok": false, "code": "CONFLICT",
  "message": "editVersion mismatch: expected 1, current 2.",
  "details": { "currentEditVersion": 2, "fileHash": "…" } }
```

### Undo and the validation gate

- Mission mutations capture an undo snapshot before writing; `scenario_undo --path P
  --edit-version N` reverts the last change (and is itself version-guarded).
- Export/publish are **gated on validation**: `scenario_export_brief`, `scenario_export`,
  and `scenario_publish` run the validator first and refuse to emit output when the
  scenario has blocking findings.

---

## Verb reference

Runnable verbs (from the dispatch switch in
[`Program.cs`](../../src/ProjectAegis.MissionEditor.Cli/Program.cs)). Flags in `[brackets]`
are optional; `flag+` may be repeated.

### Scenario lifecycle

| Verb | Required flags | Notes |
|------|----------------|-------|
| `scenario_create` | `--out` | `[--db-ref] [--policy-id] [--seed]`; defaults `baltic_patrol` / `baltic-patrol-catalog` / `42`. Errors `FILE_EXISTS` if the target already exists. |
| `scenario_validate` | `--path` | Emits `ValidationReport` (`passed`, `canExport`, `reportHash`, `findings[]`). Exit `1` on blocking findings. |
| `scenario_diff_summary` | `--before`, `--after` | Read-only id-level semantic diff of two scenario JSON files (`ScenarioSemanticDiff.Summarize`). Errors `INVALID_ARGS` / `NOT_FOUND` / `LOAD_FAILED`. See [scenario-semantic-diff.md](scenario-semantic-diff.md). |
| `scenario_export` | `--path` | Validate + prepare export package (manifest + report hash). |
| `scenario_export_brief` | `--path` | `[--out]`; validates first, writes a stub brief only when export is allowed. |
| `scenario_publish` | `--path` | Validate + export publish gate. |
| `scenario_simulate_sample` | `--path` | `[--ticks N]` (default `32`); runs an isolated Baltic harness sample; reports `worldHash`, fingerprint, engagement count. |
| `scenario_undo` | `--path`, `--edit-version` | Reverts the last captured mutation. |
| `scenario_event_trace` | `--path` | `[--event ID]` (default `evt-no-fire`); structured AC-7 event debugger trace. See [`scenario-event-system.md`](scenario-event-system.md#debugger-trace-scenario_event_trace). |
| `scenario_comms_status` | `--policy` | JSON comms display settings / timeline transitions. |
| `scenario_cyber_status` | `--policy` | JSON cyber abort codes + comms coupling hints. |
| `scenario_near_future_spawn` | `--path` | Gated near-future spawn plan (CCA / hypersonic). |
| `scenario_ai_scaffold` | — | `[--brief]`; NL-planning scaffold stub (no LLM in the blocking path). |
| `scenario_migrate_preview` | — | `[--path] [--target]`; previews a DB migration with snapshot rollback demo. |
| `scenario_umpire_snapshot` | — | `[--path]`; adjudication-workspace freeze/step/inject/resume demo. |

### Mission authoring (all mutating → require `--edit-version`)

| Verb | Required flags | Notes |
|------|----------------|-------|
| `mission_add_patrol` | `--path`, `--edit-version`, `--id` | `--unit U+`, `--wp lat,lon+`; needs **≥3** waypoints (`INVALID_ZONE`) and ≥1 unit (`NO_UNITS`). |
| `mission_update_patrol` | `--path`, `--edit-version`, `--id` | `[--unit U]+ [--wp lat,lon]+`. |
| `mission_add_strike` | `--path`, `--edit-version`, `--id` | `--unit U`, `--target T+`. |
| `mission_update_strike` | `--path`, `--edit-version`, `--id` | `[--unit U]+ [--target T]+`. |
| `mission_add_ferry` | `--path`, `--edit-version`, `--id` | `[--unit U]+ --destination D`. |
| `mission_update_ferry` | `--path`, `--edit-version`, `--id` | `[--unit U]+ [--destination D]`. |
| `mission_add_support` | `--path`, `--edit-version`, `--id`, `--role` | `--role Tanker\|AEW\|EW`, `[--unit U]+ [--wp lat,lon]+`. |
| `mission_delete` | `--path`, `--edit-version`, `--id` | Removes a mission. |
| `mission_plan_suggest` | `--intent` | Default: heuristic keyword→mission suggestions (in-process stub; no LLM; byte-stable). Opt-in `--provider fake` routes through the out-of-process AI host for a validated draft + op diff — see [AI host](#ai-host-out-of-process). |

### Event authoring (mutating → require `--edit-version`)

Deep-dive: [`scenario-event-system.md`](scenario-event-system.md).

| Verb | Required flags | Notes |
|------|----------------|-------|
| `event_add` | `--path`, `--edit-version`, `--id`, `--trigger` | `[--condition Type[:UnitId[:ZoneId]]]+ [--action Type[:UnitId]]+`. Upserts by id; response has `fireOrder`. Tokens accept `:` or `,`. |
| `event_update` | (same as `event_add`) | Alias of `event_add` (upsert). |
| `event_delete` | `--path`, `--edit-version`, `--id` | `EVENT_NOT_FOUND` if the id is absent. |

### Catalog (read + extend-only write gate)

| Verb | Required flags | Notes |
|------|----------------|-------|
| `catalog_platform_browse` | — | `[--db] [--max-records N]`. |
| `catalog_entity_map` | — | Entity→table map. |
| `catalog_intelligence_run` | — | `[--db]`; catalog intelligence pass. |
| `catalog_dependency_graph` | — | `[--db]`; supports `--help`. |
| `catalog_kill_chain_report` | — | `[--db]`; supports `--help`. |
| `catalog_link_report` | — | `[--db]`; supports `--help`. |
| `catalog_release_diff` | `--db`, `--from`, `--to` | Diff two release versions. Prefer the named flags — see troubleshooting. |
| `catalog_write_propose` | `--db`, `--platform`, `--sensor`, `--base-pd` | Stages a proposal batch (**extend-only** write gate). |
| `catalog_write_approve` | `--db`, `--batch` | `[--snapshot-id] [--release-version] [--enable-balance-drift]`; commits a staged batch. |
| `catalog_import_markdown` | `--db`, `--markdown` | `[--entity …] [--map-baltic-platform-ids] [--max-records N] [--chunk-size N] [--report-out P]`. |
| `catalog_mount_loadout_quarantine_triage` | `--db` | `[--entity] [--propose-json P] [--apply]`; **dry-run unless `--apply`**. |

> **Catalog writes are extend-only.** `catalog_write_propose` → `catalog_write_approve` is
> a two-step propose/approve flow; it adds rows and never mutates existing write paths (see
> `CatalogWriteGate` in [`AGENTS.md`](../../AGENTS.md#hard-invariants--never-break-these)).

### Platform Excel round-trip (ADR-011)

| Verb | Required flags | Notes |
|------|----------------|-------|
| `platform_export_xlsx` | `--out` | `[--db] [--snapshot] [--tl-tier TL-0..TL-5] [--io closedxml\|canonical]`. |
| `platform_import_xlsx` | `--db` | `[--in] [--io …]`; stages via the write gate (no auto-commit) → next step `catalog_write_approve`. |
| `platform_diff_xlsx` | — | `[--db] [--base] [--edited] [--io …]`; deterministic diff report. |

`--io closedxml` (the default for `.xlsx` paths) uses the ClosedXML adapter in
[`ProjectAegis.Data.Excel`](../../src/ProjectAegis.Data.Excel/README.md); `--io canonical` uses the
dependency-free text adapter for fully headless runs. Both satisfy the same round-trip contract.

### OSINT

| Verb | Required flags | Notes |
|------|----------------|-------|
| `osint_search` | — | `[--db]`; falls back to the committed fixture `data/osint_facts.json`; returns proposals + `logOnlyCount`. |
| `osint_staging_review` | `--db` | `[--approve batchId]`; list / approve staged OSINT proposals. |

### QA

| Verb | Required flags | Notes |
|------|----------------|-------|
| `gauntlet_oracle_eval` | `--csv` + exactly one of `--policy` / `--policy-dir` | Fail-closed post-batch oracle for the QA Gauntlet. `[--out oracle-eval.json]`. Filters CSV rows to each policy `id`, checks `gauntlet.expect` bounds + fingerprint gates; prints the JSON summary and **exits `0` iff every scenario passed, else `1`**. See [qa-gauntlet.md](qa-gauntlet.md). |

### AI-assisted authoring (opt-in, out-of-process, fake-provider only)

These verbs delegate across a process boundary to the standalone `ProjectAegis.Ai.Host`
executable (**DRG-772 / ADR-030**); provider SDKs and credentials never live in the
authoring CLI. **Fake / scripted clients only** — no paid provider is ever opened in this
slice. See [AI host](#ai-host-out-of-process) for the IPC protocol, host resolution, and
error codes.

| Verb | Required flags | Notes |
|------|----------------|-------|
| `aar_explain` | `--evidence <evidence.jsonl>` | **Off by default — pass `--enabled true` to run the fake client.** `[--artifact-root DIR] [--script draft.json]`. After-action explain over an exported JSONL evidence file; quantitative values are copied from the source report, the model supplies prose + evidence IDs only. Exit `0` = structured result (including non-`Succeeded` generation statuses); `1` = usage / `MISSING_EVIDENCE` / `NOT_FOUND` / `EVIDENCE_PARSE` (invalid or unreadable evidence JSONL) / host failure. |
| `mission_plan_suggest --provider fake` | `--intent` | Opt-in provider mode (only `--provider fake` is accepted; anything else → `PROVIDER_NOT_CONFIGURED`). Supply `--fixture CASE` or `--script PATH`. Script mode requires both `--expected-edit-version N` and `--current-edit-version N`. A missing source or missing script pin returns `INVALID_SCRIPT`. Optional flags include `[--allowed-unit U]+ [--allowed-target T]+ [--supported-mission-type M]+ [--idempotency-key K] [--db-ref REF]`. Returns a validated draft + op diff; **never applies** (apply stays a separate mission verb). |

---

## AI host (out-of-process)

See the [IPC process-boundary runbook](ai-host-ipc-process-boundary.md) for transport, binary resolution, and troubleshooting.

`aar_explain` and `mission_plan_suggest --provider fake` do **not** run AI in the CLI
process. The CLI spawns the standalone **`ProjectAegis.Ai.Host`** executable
(`net11.0`) and talks to it over a one-shot **stdin/stdout JSON** boundary
([`AiHostProcessClient`](../../src/ProjectAegis.MissionEditor.Cli/AiHostProcessClient.cs) →
[`AiHostCliRunner`](../../src/ProjectAegis.Ai.Host/Cli/AiHostCliRunner.cs), DTOs in
[`AiHostIpcContracts`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs)). This
keeps provider packages, network egress, and credentials out of the authoring CLI and the
Unity-bound assemblies — the boundary rationale is **[ADR-030](../architecture/adr-030-ai-host-boundary.md)**
(see also the temporary in-process [waiver](../architecture/waivers/waiver-mission-editor-cli-ai-host-2026-11-16.md)).

### Protocol

1. The CLI resolves the host DLL and a `dotnet` host, then starts `dotnet <ProjectAegis.Ai.Host.dll> <verb>`.
2. It writes the request DTO (one line of JSON) to the host's **stdin**, then closes stdin.
3. The host runs the verb and writes a single-line `{ "ExitCode": N, "PayloadJson": "…" }`
   frame to **stdout** (the frame is serialized with PascalCase property names; the client
   reads it case-insensitively). The CLI reads the last non-empty stdout line and prints the
   inner `PayloadJson` (the normal single-line `McpToolResult` envelope) to its own stdout.
4. Default per-call timeout is **30s**; on timeout the host process is killed.

Verb identifiers are `aar_explain` and `mission_plan_suggest`
([`AiHostIpcVerbs`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs)). The host
exits `2` for a missing/unknown verb, empty stdin, or invalid IPC JSON.

### Host & runtime resolution (`PATH` as the final fallback)

`ProjectAegis.Ai.Host.dll` is located in this order, first hit wins:

1. explicit path passed to the client (tests);
2. `AEGIS_AI_HOST_DLL` environment variable (must point at an existing file);
3. co-located next to the CLI (`AppContext.BaseDirectory`);
4. `src/ProjectAegis.Ai.Host/bin/<Config>/<tfm>/ProjectAegis.Ai.Host.dll` under the repo
   root — active build config first, then the other config, then a `net11.0` fallback.

The `dotnet` host is resolved from `AEGIS_DOTNET_HOST` → `DOTNET_HOST_PATH` → the current
process (if it is `dotnet`) → `DOTNET_ROOT` → `~/.dotnet` → bare `dotnet` on PATH.

### Error codes (CLI-synthesized when the host can't be reached)

| `code` | Meaning / fix |
|--------|---------------|
| `AI_HOST_UNAVAILABLE` | `ProjectAegis.Ai.Host.dll` was not found, or the process failed to start. Build the host (`dotnet build src/ProjectAegis.Ai.Host`) or set `AEGIS_AI_HOST_DLL`. |
| `AI_HOST_TIMEOUT` | The host did not respond within the timeout (default 30s). |
| `AI_HOST_ERROR` | For a non-zero exit the client includes host stderr when available. For an empty or malformed frame the client generates its own message. |

All three surface as the usual `{ "ok": false, "code": …, "message": … }` envelope with
exit `1`, so callers handle them like any other CLI failure.

---

## Examples

```bash
# 1. Create a scenario (note the editVersion in the output)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  scenario_create --out scratch/demo.scenario.json
# {"ok":true,"path":"scratch/demo.scenario.json","editVersion":1,"fileHash":"…"}

# 2. Add a patrol mission (edit-version must match the current value)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  mission_add_patrol --path scratch/demo.scenario.json --edit-version 1 --id patrol-1 \
  --unit u1 --wp 57.0,20.0 --wp 57.5,20.5 --wp 57.2,20.8
# {"ok":true,"missionId":"patrol-1","type":"Patrol","editVersion":2,"fileHash":"…"}

# 3. Validate before publishing
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  scenario_validate --path scratch/demo.scenario.json

# 4. Undo the last change (version-guarded)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  scenario_undo --path scratch/demo.scenario.json --edit-version 2

# 5. AI-assisted suggest via the out-of-process host (fake provider; proposal + diff, no apply)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  mission_plan_suggest --intent "Blue patrol u1" --provider fake --fixture valid-draft

# 6. After-action explain over exported evidence (opt-in; fake client)
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  aar_explain --evidence scratch/evidence.jsonl --enabled true
```

---

## MCP integration

The Unity-MCP host registers these verbs from
[`tools/mission-editor/mcp-tools.json`](../../tools/mission-editor/mcp-tools.json)
(`schemaVersion: 2`). Each tool declares an `inputSchema`; the `${placeholder}` tokens in
its `args` map to schema properties, and the wrapper scripts forward them to the CLI:

- `Invoke-MissionEditorMcp.ps1` — generic `-Command <verb> -ExtraArgs …` passthrough.
- `Invoke-ScenarioValidate.ps1`, `Invoke-ScenarioSimulateSample.ps1` — verb-specific.

A few MCP tool names alias the same CLI verb — e.g. `osint_list_staging_proposals`,
`osint_get_proposal_detail`, and `osint_submit_review_decision` all invoke
`osint_staging_review`, and `osint_digest` invokes `osint_search`. The canonical verb list
is validated in
[`McpToolsManifestTests`](../../src/ProjectAegis.MissionEditor.Cli.Tests/McpToolsManifestTests.cs)
(every required verb must appear in the manifest with an `inputSchema`).

---

## Troubleshooting & pitfalls

| Symptom | Cause / fix |
|---------|-------------|
| Exit `3`, `code: "CONFLICT"` | `--edit-version` is stale. Re-read the current `editVersion` (from `details.currentEditVersion` or by loading the file) and retry. |
| `code: "INVALID_ZONE"` on patrol | Patrol zones need **≥3** `--wp lat,lon` waypoints; each must be `lat,lon` with parseable numbers. |
| `code: "FILE_EXISTS"` on create | `scenario_create --out` refuses to overwrite; choose a new path or delete the file. |
| `catalog_release_diff` misreads the DB path as a version | Always pass `--from`/`--to` explicitly. The positional fallback skips the `--db` value, but relying on positionals is error-prone. |
| Export/brief/publish returns exit `1` with no file | Validation is blocking — run `scenario_validate --path …` and clear the findings first. |
| `event_validate` "unknown command" | `event_validate` is **not** a dispatched verb (its `EventValidateCommand` class exists but is unwired). Use `scenario_event_trace` for the read-only event debugger, and `scenario_validate` for the static-analysis findings. The mutating `event_add` / `event_update` / `event_delete` verbs **are** wired (CLI dispatch + MCP manifest). |
| Missing-flag error is plain text, not JSON | Argument-validation errors go to **stderr** and return `1`; parse stdout for the JSON envelope. |
| `code: "AI_HOST_UNAVAILABLE"` on an AI verb | `ProjectAegis.Ai.Host.dll` was not found or failed to start. Build the host (`dotnet build src/ProjectAegis.Ai.Host`) or set `AEGIS_AI_HOST_DLL` to the built DLL. See [AI host](#ai-host-out-of-process). |
| `code: "AI_HOST_TIMEOUT"` | The out-of-process host exceeded the per-call timeout (default 30s). |
| `code: "PROVIDER_NOT_CONFIGURED"` on `mission_plan_suggest` | Only `--provider fake` is supported in this slice; live providers/model/budget are owner-TBD. Drop `--provider` for the keyword stub, or pass `--provider fake`. |
| `aar_explain` returns a "disabled" result | The verb is off by default; pass `--enabled true` to run the fake client. |

---

## Related docs

| Topic | Doc |
|-------|-----|
| Assembly shape & conventions (co-located) | [`src/ProjectAegis.MissionEditor.Cli/README.md`](../../src/ProjectAegis.MissionEditor.Cli/README.md) |
| Quickstart (validate / brief / simulate / plan) | [`tools/mission-editor/README.md`](../../tools/mission-editor/README.md) |
| Validation engine design | [`adr-008-mission-editor-validation-engine.md`](../architecture/adr-008-mission-editor-validation-engine.md) |
| Headless-first command-driven UI | [`adr-010-headless-first-command-driven-ui.md`](../architecture/adr-010-headless-first-command-driven-ui.md) |
| Platform Excel round-trip | [`adr-011-platform-editor-excel-roundtrip.md`](../architecture/adr-011-platform-editor-excel-roundtrip.md) |
| AI host boundary (assemblies, egress, envelope) | [`adr-030-ai-host-boundary.md`](../architecture/adr-030-ai-host-boundary.md) |
| AI evidence contracts / envelope | [`ai-evidence-contracts.md`](ai-evidence-contracts.md) |
| QA Gauntlet oracle (`gauntlet_oracle_eval`) | [`qa-gauntlet.md`](qa-gauntlet.md) |
| Requirement (Agentic Mission Editor) | [`Game-Requirements/requirements/11-Agentic-Mission-Editor.md`](../../Game-Requirements/requirements/11-Agentic-Mission-Editor.md) |
| Build / test / CI-parity commands | [`../../README.md`](../../README.md), [`../../AGENTS.md`](../../AGENTS.md) |
| Local editor setup / ENOSPC | [`local-dev-environment.md`](local-dev-environment.md) |
