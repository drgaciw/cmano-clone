# ADR-030: AI Host Boundary — Separate Assemblies, Egress, Artifact Envelope

## Status

**Accepted** — 2026-11-15. **Owner confirmation 2026-12-24:** drg amtd confirmed ADR-030 acceptance in his own words (direct owner confirmation, Stage 1B). The earlier delegated-acceptance note is replaced. Waive was not chosen. This confirmation does not accept ADR-013 or ADR-039.

## Date

2026-11-15

## Last Verified

2026-12-24 — owner confirmation recorded (see Status). Historical gate evidence: DRG-733 (`AiHostBoundaryGateTests`) green on draft [#853](https://github.com/drgaciw/cmano-clone/pull/853) (`68dc0ad0` CI incl. inspect); Baltic hash `17144800277401907079` / `DelegationBridge` hotpath untouched.

## Decision Makers

Owner / Technical Director (drg amtd). Direct owner confirmation recorded 2026-12-24. Historical 2026-11-15 path was delegation to Projects Manager + Decision; that delegated note is no longer the acceptance citation. Linear: [DRG-733](https://linear.app/drgamtd-workspace/issue/DRG-733). Parent epic [DRG-723](https://linear.app/drgamtd-workspace/issue/DRG-723).

## Summary

Project Aegis will host Microsoft.Extensions.AI and related packages only in dedicated `net11.0` AI assemblies (`ProjectAegis.Ai.Host` and siblings). Unity-bound `netstandard2.1` projects and `Assets/Plugins/ProjectAegis` must never reference or receive those packages. Evidence leaves the host only through a versioned artifact envelope with side filtering before prompt construction; evidence text is untrusted data. Catalog-source / clean-room policy is **not** decided here; it is parked on [ADR-039](adr-039-catalog-source-and-clean-room-policy.md) (**Proposed — NEEDS_OWNER + legal counsel**). ADR-013 remains scenario-import only and Proposed.

**Decision (tick / network boundary):** `ProjectAegis.Sim` and `ProjectAegis.Delegation` make **no** network or LLM calls on the simulation path. AI output reaches the sim **only** as validated, human-approved artifacts, **never** on the tick path. Optional `Delegation/Hindsight/` memory sidecar HTTP (non-tick, non-LLM) is a documented exception outside that path; AI provider calls stay in `Ai.Host` only.

## Engine Compatibility

| Field | Value |
|-------|-------|
| Engine | Unity 6.3 LTS client + .NET 11 headless |
| Unity APIs | None on the AI host path |
| Targets | AI host: `net11.0` only; Contracts: `netstandard2.1;net11.0` with **zero** PackageReference |
| Risk | MEDIUM product risk if packages leak into Unity Plugins via `copy-delegation-assemblies.sh` |

## ADR Dependencies

| Relationship | ADR / artifact |
|--------------|----------------|
| **Depends on** | ADR-001 (assembly boundary), ADR-006 (data read/write split), ADR-014 (no Lua / no arbitrary execution on authoring path), ADR-015 (agent-authored scenario transparency — referenced for envelope provenance / agent-authored label; **do not block** Wave 0 on ADR-015 status), ADR-019 (read-only order log for AAR). Catalog-source policy is ADR-039 (placeholder, not a dependency that authorizes egress rules) |
| **Enables** | Wave 1+ AI slices (provider adapters, retrieval, evaluation lanes) |
| **Conflicts with** | None — additive. Does not authorize paid provider calls in CI |

### Note 2026-11-16 (DRG-771 Lane A) — ADR-013 dependency provisional

ADR-030 previously cited ADR-013 as a dual-track CMO firewall. ADR-013 covers scenario import only and remains **Proposed**. **Amended 2026-12-24:** catalog-source policy is parked on ADR-039 as a problem-statement placeholder. This note does **not** accept ADR-013, does **not** decide ADR-039, and does **not** change ADR-030 Status.

## Decision

### 1. Separate AI assemblies

| Assembly | TFM | May reference Microsoft.Extensions.AI* |
|----------|-----|----------------------------------------|
| `ProjectAegis.Ai.Contracts` | `netstandard2.1;net11.0` | **No** — zero PackageReference |
| `ProjectAegis.Ai.Host` (and future AI-only hosts) | `net11.0` | Yes |
| Data / Sim / Delegation / UnityAdapter | `net11.0;netstandard2.1` | **No** on either TFM for AI/provider packages |

`tools/copy-delegation-assemblies.sh` copies every DLL from the UnityAdapter `netstandard2.1` publish into Unity. Any AI package on a shared project would ship into the plug-in folder. Architecture tests under `AiHostBoundaryGateTests` enforce the package and Plugins DLL fences, plus Sim / non-Hindsight Delegation source scans that reject `System.Net.Http`, `HttpClient`, and `Socket` usage.

### 2. Egress rule

- No proprietary CMO `*.db3` content may enter prompts, fixtures, or evidence artifacts. ADR-013 stays scenario-import only.
- Catalog-source legality for other feeds is **undecided** pending ADR-039 (NEEDS_OWNER + legal counsel). This ADR makes no legal finding.
- AI fixtures and evidence use repository-public synthetic content only.
- Network egress to paid providers is out of CI and out of agent default runs unless the owner explicitly authorizes a live lane.

### 3. Artifact envelope

Every AI generation result is an envelope with:

| Field | Role |
|-------|------|
| Schema version | Contracts freeze (`AiContractSchema.Version`) |
| Generation status | Success / failure / denial / empty / malformed lanes |
| Viewing side | Side filter applied before prompt construction |
| Evidence IDs | `{fingerprint-prefix}:{SequenceId}` |
| Structured facts | Machine-readable facts separate from prose |
| **Prompt version** | Provenance — which prompt/template produced the artifact (ADR-015 agent-authored labeling can derive later) |
| **Rationale** | Provenance — short structured reason / model summary bound to the artifact |
| **Diff / content hash** | Provenance — hash of proposed content or diff so stale applies are refused |
| **Approving id** | Provenance — human (or gated) approver identity when the artifact is accepted |

Contracts freeze the DTO shape (DRG-730); Host validates and persists. ADR-015 remains the labeling policy reference — Wave 0 does not block on ADR-015 being Accepted.

### 4. Side filtering before prompt construction

Two-sided order logs must filter to the viewing side before any prompt or retrieval construction. Hidden-side entries must not appear in evidence text shown to the other side (fixtures under DRG-732 encode the expected cut).

### 5. Evidence text is untrusted data

Order-log fields, scenario names, briefs, and unit names may embed instructions. Treat all evidence text as untrusted data for prompt construction; never execute content from evidence as code or shell. Authoring/validation paths remain free of `Process.Start` (existing gate) and of .NET 11 `Process.Run*` / `RunAndCapture` / `StartAndForget` / `SafeProcessHandle.Start` (this ADR's extended gate).

## Alternatives considered (rejected)

| Option | Why rejected |
|--------|----------------|
| An AI folder inside the Mission Editor CLI | Couples provider SDKs and credentials to the authoring CLI; conflicts with credential-free CI and shared `netstandard2.1` publish. Prefer thin CLI verbs calling a separate `Ai.Host`. |
| AI packages on shared or Unity-bound projects | `copy-delegation-assemblies.sh` would ship AI DLLs into `Assets/Plugins/ProjectAegis`. Forbidden by the package-leak gate. |
| `.NET 11` `Process.Run*` helpers for validation | Shelling out from authoring/validation contradicts ADR-014 / requirement 11 (no arbitrary code execution on that path). Validators stay in-process; Process helpers rejected except Unity-to-host process boundary outside this ADR's authoring scan. |

## Consequences

- Wave 0 ADR-030 exit item is **satisfied** (Accepted 2026-11-15). Draft #853 may still require owner merge authorization for the gates + ADR file.
- Slice hosts land later; Contracts may merge before Host.
- Traceability index update is owned by the integration issue (DRG-735), not this ADR PR.

## Follow-ups (not blockers)

1. **Hindsight sidecar hygiene** — keep `Delegation/Hindsight/` free of AI provider packages and off the tick path (current exclusion is HTTP memory sidecar only; strengthen/gate if needed).
2. **Contracts / Plugins no-op gates** — `Ai.Contracts` zero-PackageReference and Plugins AI-DLL scans arm fully once DRG-730 (`Ai.Contracts`) lands and the Plugins folder is present in the tree under test.

## Decision record

| Choice | Result |
|--------|--------|
| **Accept** | Chosen — confirmed by drg in his own words 2026-12-24. Historical 2026-11-15 delegated path is superseded as the citation |
| **Waive** | Not chosen |

## References

- Plan: `docs/superpowers/plans/2026-11-12-dotnet-11-ai-feature-integration.md`
- Gate: `src/ProjectAegis.Data.Tests/Architecture/AiHostBoundaryGateTests.cs`
- Related: ADR-001, ADR-006, ADR-013 (scenario import, Proposed), ADR-014, ADR-015, ADR-019, ADR-039 (catalog-source placeholder); DRG-730 / DRG-732 / DRG-733
