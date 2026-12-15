# ProjectAegis.Ai.Host

Standalone `net11.0` **executable** (`OutputType=Exe`): the out-of-process AI host that
`ProjectAegis.MissionEditor.Cli` spawns and talks to over **stdin/stdout JSON** (DRG-772 / ADR-030).
It is the only assembly allowed to reference `Microsoft.Extensions.AI` (ADR-030 §1); the CLI must not
reference it in-process.

## Wave 0 skeleton (DRG-731)

- DI composition via `AiHostComposer.AddProjectAegisAiHost`
- `FakeChatClient` (`IChatClient`) — scripted offline responses only
- `AtomicArtifactStore` — temp write → validate → atomic publish
- Telemetry (`AiHostTelemetry`) excludes secrets and full prompt bodies

## IPC entry point (DRG-772)

- `Program.Main` → `AiHostCliRunner.RunAsync(args, Console.In/Out/Error)` dispatches exactly one verb
  per invocation, reads the request JSON from stdin, and writes a single-line `AiHostIpcResponse`
  frame (`{"ExitCode","PayloadJson"}`) to stdout.
- Verbs (`Cli/`): `aar_explain` → `AarExplainHostHandler`, `mission_plan_suggest` →
  `MissionPlanSuggestHostHandler`. Wire DTOs live in `ProjectAegis.Ai.Contracts`.
- Process exit code is `0` once a frame is written and `2` only on a framing error (missing/unknown
  verb, empty stdin, invalid request JSON); the semantic exit code travels inside the frame.

**Dependencies:** `Ai.Contracts`, `Data`, `Delegation`, plus `Microsoft.Extensions.AI` + DI.

**Fences:** In `ProjectAegis.sln` with `ProjectAegis.Ai.Host.Tests` (DRG-735). No provider SDKs (fake / scripted clients only). No `Process.Start`
/ `Process.Run*` from the host. No paid network calls.

See also: [ADR-030 AI host boundary](../../docs/architecture/adr-030-ai-host-boundary.md) ·
[frozen wire DTOs (`Ai.Contracts`)](../../docs/engineering/ai-evidence-contracts.md) ·
[AI host IPC process-boundary runbook](../../docs/engineering/ai-host-ipc-process-boundary.md).
