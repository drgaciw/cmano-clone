# AI host IPC process boundary — `ProjectAegis.Ai.Host` ⇄ CLI

Developer runbook for the **out-of-process boundary** between the authoring CLI
([`ProjectAegis.MissionEditor.Cli`](../../src/ProjectAegis.MissionEditor.Cli)) and the standalone
AI host executable ([`ProjectAegis.Ai.Host`](../../src/ProjectAegis.Ai.Host)). The CLI never
references the AI host in-process; it spawns it as a child `dotnet` process and talks to it over a
one-shot **stdin/stdout JSON** protocol using the zero-dependency
[`ProjectAegis.Ai.Contracts`](ai-evidence-contracts.md) DTOs (DRG-772).

> **ADR / scope.** The split satisfies [`ADR-030`](../architecture/adr-030-ai-host-boundary.md)'s
> preferred boundary — "thin CLI verbs calling a separate `Ai.Host`" — and closed the temporary
> in-process `ProjectReference` waiver
> ([`waiver-mission-editor-cli-ai-host-2026-11-16.md`](../architecture/waivers/waiver-mission-editor-cli-ai-host-2026-11-16.md),
> Exited by DRG-772). The DTOs that cross the boundary sit under the
> [`ADR-010`](../architecture/adr-010-headless-first-command-driven-ui.md) §2–3 presentation-client
> seam and the [`ADR-001`](../architecture/adr-001-sim-assembly-boundary.md) adapter boundary. This
> is the authoring/evidence path — **not** the sim tick path, which makes no process, network, or
> LLM calls. Do **not** cite Git ADR-018 (that is sensor side-picture / datalink).

This doc covers the transport only. The **DTO shapes** are in
[ai-evidence-contracts.md](ai-evidence-contracts.md); the **authoring/adjudication semantics** behind
the two verbs are in [scenario-ai-authoring-and-adjudication.md](scenario-ai-authoring-and-adjudication.md);
the **package/no-network fences** that keep AI off the engine-bound assemblies are enforced by the
`AiHostBoundaryGateTests` architecture gate and documented in
[`ADR-030`](../architecture/adr-030-ai-host-boundary.md) §Decision.

---

## Why it exists

Putting the AI host inside the authoring CLI would couple provider SDKs and credentials to a
`netstandard2.1`-adjacent, Unity-copied code path (ADR-030's rejected alternative). Instead the CLI
holds only a thin client and the `Ai.Contracts` DTOs; everything that touches
`Microsoft.Extensions.AI` lives in the `net11.0`-only `Ai.Host` executable. The boundary is pinned
by tests (below), so the in-process edge cannot silently return.

## Topology

```
ProjectAegis.MissionEditor.Cli  (net11.0;netstandard2.1 — NO Microsoft.Extensions.AI)
  └── AiHostProcessClient.InvokeAsync(verb, request)
        │  spawn: <dotnet>  ProjectAegis.Ai.Host.dll  <verb>
        │  stdin  ← request JSON (single line, UTF-8, no BOM), then stdin closed
        ▼
ProjectAegis.Ai.Host  (net11.0 Exe — owns Microsoft.Extensions.AI, FakeChatClient)
  └── AiHostCliRunner.RunAsync(args, stdin, stdout, stderr)
        └── {verb} handler (AarExplainHostHandler | MissionPlanSuggestHostHandler)
        │  stdout → one line: AiHostIpcResponse { ExitCode, PayloadJson }
        ▼
  client reads the LAST non-empty stdout line → AiHostIpcResponse → CLI prints PayloadJson,
  returns the frame's ExitCode
```

Client: [`AiHostProcessClient`](../../src/ProjectAegis.MissionEditor.Cli/AiHostProcessClient.cs).
Host entry: [`Program.cs`](../../src/ProjectAegis.Ai.Host/Program.cs) →
[`AiHostCliRunner`](../../src/ProjectAegis.Ai.Host/Cli/AiHostCliRunner.cs).

---

## The protocol

- **One process per call.** The client starts the host, writes the request, closes stdin, waits for
  exit, then reads stdout/stderr. There is no long-lived server and no framing beyond "verb in
  `argv[0]`, one JSON request on stdin, one JSON response frame on stdout".
- **JSON options** are identical on both sides: `WriteIndented = false` (so the request and the
  response frame are each a single line) and `PropertyNameCaseInsensitive = true`. The client reads
  the **last non-empty line** of stdout as the frame, so any incidental host logging that precedes
  the frame is tolerated.
- **The response frame** is [`AiHostIpcResponse(int ExitCode, string PayloadJson)`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs).
  `PayloadJson` is itself a JSON document (camelCase) — the structured verb result — which the CLI
  verb writes verbatim to its own stdout.

### Verbs

| Verb constant (`AiHostIpcVerbs`) | Request DTO | CLI verb | Notes |
|----------------------------------|-------------|----------|-------|
| `aar_explain` | [`AiHostAarExplainRequest`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs) | `aar_explain --evidence <f.jsonl> [--enabled true] [--artifact-root DIR] [--script draft.json]` | Opt-in AAR explain over exported JSONL evidence (DRG-744). Off unless `--enabled true`. Fake/scripted client only. |
| `mission_plan_suggest` | [`AiHostMissionPlanSuggestRequest`](../../src/ProjectAegis.Ai.Contracts/AiHostIpcContracts.cs) | `mission_plan_suggest --intent <text> --provider fake (--fixture <case> \| --script <f.json> --expected-edit-version N --current-edit-version M)` | Opt-in `--provider fake` authoring proposal (DRG-747). Yields a validated draft + op diff; **never applies** — apply stays a separate `mission_add_*` verb. The default keyword path (no `--provider`) stays in-process and never spawns the host. |

> Only `--provider fake` is supported. There is **no live-provider path**: the host always runs a
> `FakeChatClient` / scripted client, never a paid provider, and never reads credentials
> (DRG-728 is out of scope).

---

## Exit codes

There are **two** independent exit-code levels. The host **process** exit code tells the client
whether the protocol itself succeeded; the **frame `ExitCode`** is the verb's own result and is what
the CLI returns to the shell.

**Process exit code** (from `AiHostCliRunner`):

| Code | Meaning |
|------|---------|
| `0` | A verb handler ran and wrote a response frame — **even when that frame's own `ExitCode` is non-zero**. |
| `2` | Protocol error before any handler: missing verb, empty stdin, unknown verb, or malformed request JSON. Detail goes to **stderr**; no frame is written. |

**Frame `ExitCode`** (inside `PayloadJson`'s envelope; the value the CLI verb returns):

| Code | Meaning |
|------|---------|
| `0` | Structured result produced. For `aar_explain` this includes any `GenerationStatus` (success, denial, malformed, …). For `mission_plan_suggest` it means a `ValidDraft` outcome. |
| `1` | Handler-level error: `MISSING_EVIDENCE`, `NOT_FOUND`, `EVIDENCE_PARSE`, `MISSING_INTENT`, `INVALID_SCRIPT`, or a non-`ValidDraft` propose outcome. |
| `3` | `mission_plan_suggest` edit-version conflict (stale scenario revision; re-pin `--expected-edit-version`). |

**Client-synthesized frames** — when the client cannot reach a well-behaved host it fabricates a
frame with `ExitCode = 1` and a camelCase `{ ok:false, code, message }` payload:

| `code` | When |
|--------|------|
| `AI_HOST_UNAVAILABLE` | `ProjectAegis.Ai.Host.dll` could not be located, or the process failed to start. |
| `AI_HOST_ERROR` | The host exited non-zero (e.g. the process-level `2` above), returned an empty/malformed frame, or its stdout could not be parsed. |
| `AI_HOST_TIMEOUT` | The host did not finish within the timeout (default **30 s**); the process tree is killed. |

The CLI also performs a few **local pre-checks before spawning** the host (e.g. `aar_explain` with a
missing/absent `--evidence`, or a blank `--intent`); those return frame `ExitCode 1` without starting
a process.

---

## How the client finds the host and `dotnet`

Resolution is deterministic and does **not** rely on the global `PATH`, so it behaves the same from
the IDE, `dotnet test`, and CI.

**`ProjectAegis.Ai.Host.dll`** ([`ResolveHostDllPath`](../../src/ProjectAegis.MissionEditor.Cli/AiHostProcessClient.cs)), first match wins:

1. explicit `hostDllPath` passed to the client constructor (must exist);
2. `AEGIS_AI_HOST_DLL` environment variable (must exist);
3. co-located `ProjectAegis.Ai.Host.dll` next to the CLI assembly;
4. walking up repo roots to `src/ProjectAegis.Ai.Host/bin/<config>/<tfm>/` — active config first, then
   the other config, then a `net11.0` fallback TFM.

If nothing resolves, the call returns `AI_HOST_UNAVAILABLE` (the host is **optional**; the keyword
path still works).

**The `dotnet` host** ([`ResolveDotnetPath`](../../src/ProjectAegis.MissionEditor.Cli/AiHostProcessClient.cs)),
first match wins: explicit ctor path → `AEGIS_DOTNET_HOST` → `DOTNET_HOST_PATH` → the current
`dotnet` process → `DOTNET_ROOT/dotnet` → `~/.dotnet/dotnet` → bare `dotnet` on `PATH`.

The two `AEGIS_*` overrides exist so tests and CI can pin an exact DLL/runtime without a published
layout; `AiHostProcessClient.Default` (used by the CLI) takes none of them and relies on the search
above.

---

## Running it locally

```bash
# From repo root, with dotnet 11.0.100 on PATH. Build the host so the client can find its DLL:
dotnet build src/ProjectAegis.Ai.Host/ProjectAegis.Ai.Host.csproj -c Debug

# Drive the host directly over the IPC protocol (verb in argv, JSON request on stdin):
echo '{"evidencePath":"tests/ai-fixtures/aar-explain/evidence.jsonl","enabled":false}' \
  | dotnet src/ProjectAegis.Ai.Host/bin/Debug/net11.0/ProjectAegis.Ai.Host.dll aar_explain
# → one line: {"ExitCode":0,"PayloadJson":"{\"ok\":true,\"verb\":\"aar_explain\",\"status\":\"ProviderUnavailable\",...}"}
#   (frame fields are PascalCase; the inner PayloadJson is a camelCase JSON string)

# Or go through the CLI verb (spawns the host for you):
dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  aar_explain --evidence tests/ai-fixtures/aar-explain/evidence.jsonl

dotnet run --project src/ProjectAegis.MissionEditor.Cli -- \
  mission_plan_suggest --intent "Blue patrol u1" --provider fake --fixture valid-draft
```

---

## Troubleshooting

| Symptom | Cause / fix |
|---------|-------------|
| CLI prints `{"ok":false,"code":"AI_HOST_UNAVAILABLE",...}` | The host DLL was not found. Build `ProjectAegis.Ai.Host` for the config you are running, or set `AEGIS_AI_HOST_DLL` to the built DLL. The keyword path (`mission_plan_suggest` without `--provider`) does not need the host. |
| `AI_HOST_ERROR` with a stderr-style message | The host exited non-zero. A `requires a verb` / `requires a JSON request on stdin` / `Unknown … verb` / `Invalid IPC JSON` message means a **process-level `2`** (bad argv or stdin) — check the verb name and that you piped a single JSON object. |
| `AI_HOST_TIMEOUT after 30s` | The child never produced a frame within the timeout. Reproduce by invoking the DLL directly (see above) to see its stderr; construct `AiHostProcessClient` with a larger `timeout` only for genuinely slow fixtures. |
| `mission_plan_suggest` returns `ExitCode 3` / a conflict code | Stale scenario revision. Re-pin `--expected-edit-version` to the open scenario's current edit version and retry. |
| `--provider` rejected with "Only --provider fake is supported" | By design — there is no live provider lane. Use `--provider fake` with `--fixture` or `--script`. |
| Host picks the wrong `dotnet` | Set `AEGIS_DOTNET_HOST` (or `DOTNET_HOST_PATH`) to the intended `dotnet` binary; the resolver prefers these over `PATH`. |

---

## Boundary invariants (do not regress)

- `ProjectAegis.MissionEditor.Cli.csproj` holds **no** `ProjectReference` to `ProjectAegis.Ai.Host`,
  and the CLI assembly references **no** `Microsoft.Extensions.AI*` — the AI host runs
  out-of-process only.
- The host path is **fake/scripted only**; no paid provider, no credentials, no network egress.
- This is the authoring/evidence path; nothing here runs on the sim tick (ADR-030 §Decision).

These are pinned by
[`AiHostProcessBoundaryTests`](../../src/ProjectAegis.MissionEditor.Cli.Tests/AiHostProcessBoundaryTests.cs)
(5 tests: no in-process AI reference, deterministic DLL/`dotnet` resolution, structured
`AI_HOST_UNAVAILABLE`, clean unknown-verb handling) and
[`AiHostCliRunnerTests`](../../src/ProjectAegis.Ai.Host.Tests/Cli/AiHostCliRunnerTests.cs)
(4 tests: verb dispatch, protocol-error exit `2`, bad-JSON handling), plus the csproj reference-graph
pin in `CsprojReferenceGraphPinTests`.

---

## Related references

- [ai-evidence-contracts.md](ai-evidence-contracts.md) — the `ProjectAegis.Ai.Contracts` DTO shapes that cross this boundary.
- [scenario-ai-authoring-and-adjudication.md](scenario-ai-authoring-and-adjudication.md) — the authoring/adjudication semantics behind the two verbs.
- [`ADR-030`](../architecture/adr-030-ai-host-boundary.md) — the host boundary, egress rule, and artifact envelope.
- [`waiver-mission-editor-cli-ai-host-2026-11-16.md`](../architecture/waivers/waiver-mission-editor-cli-ai-host-2026-11-16.md) — the in-process edge this split removed (Exited by DRG-772).
- [`ProjectAegis.MissionEditor.Cli/README`](../../src/ProjectAegis.MissionEditor.Cli/README.md) — the full CLI verb surface.
