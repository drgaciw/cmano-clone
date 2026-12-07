# ProjectAegis.Ai.Host

Standalone `net11.0` AI host executable (origin DRG-731; split out-of-process by DRG-772 / [ADR-030](../../docs/architecture/adr-030-ai-host-boundary.md)).
It owns everything that touches `Microsoft.Extensions.AI`, so the authoring CLI never
references a provider SDK in-process. The CLI spawns this exe and talks to it over a
one-shot stdin/stdout JSON protocol — see the
[AI host IPC process-boundary runbook](../../docs/engineering/ai-host-ipc-process-boundary.md).

- `Program.Main` → `AiHostCliRunner.RunAsync` — stdin/stdout JSON IPC entry point
- IPC verbs (`AiHostIpcVerbs`): `aar_explain`, `mission_plan_suggest` — fake/scripted only
- DI composition via `AiHostComposer.AddProjectAegisAiHost`
- `FakeChatClient` (`IChatClient`) — scripted offline responses only
- `AtomicArtifactStore` — temp write → validate → atomic publish
- Telemetry excludes secrets and full prompt bodies

**Fences:** in `ProjectAegis.sln` as of DRG-735 (with `ProjectAegis.Ai.Host.Tests`). No provider SDKs. No `Process.Start` / `Process.Run*` (dynamic-execution gate). No paid network calls.
