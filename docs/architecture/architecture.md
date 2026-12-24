# Project Aegis — Master Architecture

> **Status:** Living draft — **Release hold** (post-S93 / post-gauntlet; adequate for Release engineering; Launch **not** cleared)  
> **Last Updated:** 2026-07-15  
> **Stage:** **Release** (`production/stage.txt`) — Launch not advanced  
> **Closed through:** S81–S88 SE + ME P2 + PE complete; S89–S95 Release continuity through gauntlet productization  
> **Verification floor:** suite **≥1638/0f**; Baltic hash **`17144800277401907079`** (immutable unless golden ADR)  
> **Architecture authority:** `architecture-review-post-s93-2026-07-14.md` — ⚠️ **not resolvable from `main`**: it exists only on the unmerged draft branch `stack/post-editor/s93-asset-production` (PR #324, commit `805070e`). Until that PR merges, the operative authority is [architecture-re-matrix-post-s93-s96-2026-07-15.md](architecture-re-matrix-post-s93-s96-2026-07-15.md). See [DRG-41 gate](../../production/gate-checks/architecture-concerns-gate-2026-07-24.md).  
> **Engine:** Unity 6.3 LTS (6000.3.27f2) + C# / .NET 11 (SDK 11.0.100; managed headless-first sim; ADR-005 DOTS/ECS superseded 2026-07-07) — [Unity VERSION](../engine-reference/unity/VERSION.md), [.NET / Learn](../engine-reference/dotnet/README.md)  
> **GitNexus repo:** `cmano-clone` (refer to `.gitnexus/meta.json` for current symbol, relationship, and execution flow counts; re-analyze @ HEAD if stale)

## Purpose

Translate approved requirements and GDDs into a **modular, deterministic, agent-aware** technical blueprint. This document defines assembly boundaries, tick ordering, and integration contracts—especially between the **future simulation core** and the **existing delegation layer** (`ProjectAegis.Delegation`).

## Post-S93 / Gauntlet architecture state (S96)

| Item | State |
|------|-------|
| Editors (SE / ME P2 / PE) | **Complete** (headless-first; PNG/Unity Editor pack deferred) |
| Gauntlet / oracle QA | **Oracle fail-closed landed** (Track A); suite floor **≥1638/0f** |
| Release hold | **Cleared for Release engineering** — do **not** claim Launch readiness |
| Post-S93 review | ⚠️ **Stranded on unmerged PR #324** (`stack/post-editor/s93-asset-production` @ `805070e`) — verdict **CONCERNS** for **Launch only**. Not resolvable from `main` until that PR merges. |
| Layer re-matrix (S96) | [architecture-re-matrix-post-s93-s96-2026-07-15.md](architecture-re-matrix-post-s93-s96-2026-07-15.md) — **operative authority on `main`** |
| Arch-docs CONCERNS | Remediated 2026-07-24 — [architecture-concerns-gate-2026-07-24.md](../../production/gate-checks/architecture-concerns-gate-2026-07-24.md) |
| CRITICAL hub playbook | [`production/agentic/critical-hub-merge-playbook-2026-07-14.md`](../../production/agentic/critical-hub-merge-playbook-2026-07-14.md) |

**CRITICAL hubs (upstream, GitNexus impact summary):**

| Symbol | Upstream | Constraint |
|--------|----------|------------|
| `ScenarioDocumentEditor` | **233** CRITICAL | Single authoring hub — impact first; prefer CLI/authoring seams |
| `CatalogWriteGate` | **186** CRITICAL | **Extend-only** — no rewrite |
| `DelegationBridge` | **142** CRITICAL | **ZERO hotpath** touch |
| `PatrolCandidateEngagePolicy` | **111** CRITICAL | Engage doctrine seam |
| `BalticReplayHarness` | **62** CRITICAL | Replay + gauntlet consumers; read/test/verify first |

Determinism hash **`17144800277401907079`** remains the production Baltic golden unless explicitly golden-updated with ADR. Stage stays **Release**; Launch commercial surface is out of scope for this document refresh.

## Executive Summary

| Layer | Assembly | Responsibility |
|-------|----------|----------------|
| **Data** | `ProjectAegis.Data` | Platform DB, scenario packages, policy templates |
| **Simulation** | `ProjectAegis.Sim` | World state, sensors, engage, logistics, policy eval (pure C#) |
| **Delegation** | `ProjectAegis.Delegation` | Controllers, autonomy, decision pipeline, decision log (exists) |
| **Bridge** | `ProjectAegis.Delegation.UnityAdapter` | `ISimWorldSnapshot`, `IOrderSink`, tick glue (exists) |
| **Presentation** | `ProjectAegis.Unity` | Rendering, C2 UI, editor surfaces |

**Rule:** Simulation logic never references UnityEngine. UI never mutates sim state except via commands.

## System Context Diagram

```mermaid
flowchart TB
  subgraph presentation [Presentation]
    UI[C2 UI / Mission Editor]
  end
  subgraph delegation [Delegation - exists]
    ORCH[DelegationOrchestrator]
    AG[AgentController]
    LOG[DecisionLog / IOrderLog]
  end
  subgraph sim [Simulation - to build]
    TICK[SimTickRunner]
    POL[IPolicyEvaluator]
    SENS[DetectionSystem]
    ENG[IEngagementResolver]
    WORLD[WorldState]
  end
  subgraph data [Data]
    DB[(Platform DB)]
    SCEN[Scenario Package]
  end
  UI -->|commands| ORCH
  UI -->|read-only| WORLD
  ORCH --> AG
  AG -->|Order| ORCH
  ORCH -->|IOrderSink| TICK
  TICK --> SENS --> WORLD
  TICK --> POL --> ENG
  TICK --> LOG
  DB --> WORLD
  SCEN --> POL
```

## Fixed Timestep Tick Pipeline

Intended deterministic order. **This is the target pipeline, not a description of one unified code path** — two steps are implemented only in the headless replay harness today (marked ⚠️).

| Step | System | Output | Scope |
|------|--------|--------|-------|
| 1 | Ingest player/MCP commands | Command queue | both |
| 2 | ⚠️ Apply mission timeline / events | Mission state | **harness only** |
| 3 | Movement & kinematics (coarse) | Positions | both |
| 4 | **Detection tick** (sorted emitter-target pairs) | Contact changes | both |
| 4b | ⚠️ Datalink side-picture merge | Shared contacts | **harness only** |
| 5 | Build `ObservedState` / `ISimWorldSnapshot` | Per-side picture | both |
| 6 | **Delegation tick** (`DelegationOrchestrator.Tick`) | `Order` list | both |
| 7 | **Policy evaluate** each order/intent | Allow / FireAbortReason | both |
| 8 | **Engagement resolve** legal fires | Launches, damage | both |
| 9 | Logistics (fuel, magazine) | Readiness | both |
| 10 | **Append order log** | Immutable entries | both |
| 11 | Optional UI snapshot | View models | both |

Steps 6–7 today are collapsed in Delegation; **split policy into Sim** when `ProjectAegis.Sim` lands (see ADR-002).

### ⚠️ Harness-scoped steps (verified 2026-07-26 against `main`)

Steps **2** and **4b** run **only** inside `BalticReplayHarness.RunCore` — the headless CLI / replay-verify / gauntlet runner. They do **not** execute during interactive Unity play:

| Evidence | Result |
|---|---|
| `SimTickPipeline` mission references | **0** — no mission step exists |
| `SimTickPipeline` datalink references | **0** |
| Sole production caller of `MissionRuntime.Tick` | `BalticReplayHarness.cs:347` |
| Sole production caller of `DatalinkSidePictureMerger.Merge` | `BalticReplayHarness.cs:386` |
| Unity interactive host (`DelegationBridgeHost`) | calls only `MissionListBridge.ProjectFrom` — a **read-only display projection**, not execution |

Governing decisions: [ADR-021](adr-021-mission-timeline-runtime.md) §Decision 1 (mission timeline is headless/CI-scoped, accepted as current scope) and [ADR-018](adr-018-sensor-side-picture-datalink.md) §Decision A1 (datalink merge stays harness-local).

Do not read this table as a guarantee that a step observed in a replay run also fires in the player. If either step is ever promoted into `SimTickPipeline`, update this section and the governing ADR together.

## Key Interfaces

### `ISimWorldSnapshot` (exists — extend)

Read-only battlespace view for controllers: contacts, own units, mission hints, comms degradation flags.

### `IPolicyEvaluator` (new — Sim)

```csharp
PolicyVerdict Evaluate(in PolicyContext ctx, in ActionRequest request);
// PolicyContext carries PolicySnapshot + effective policy
// Returns Allow | Deny(FireAbortReason) | Defer
```

**Migration:** `IRoeFilter` becomes adapter over `IPolicyEvaluator` for backward compatibility until tests migrate (GitNexus **HIGH** on `IRoeFilter`).

### `IEngagementResolver` (new — Sim)

Single entry for manual, agent, and mission-auto engage (doc 14).

### `IOrderLog` (evolve from `DecisionLog`)

Union of: `DecisionRecord`, `PolicyDenial`, `Engagement`, `ContactChange`, `PolicyUpdate`, `PlayerOrder`.

Append-only; `simTick` + `sequenceId` ordering (doc 17).

### `IOrderSink` (exists)

`OrderDispatcher` applies orders to Unity/sim entities.

## Layer Rules

1. **No Unity in Sim or Delegation core** assemblies.  
2. **Seeded RNG** only via `SeededRng` / `DeterministicHash` patterns (DET-001).  
3. **No `DateTime.Now`** or unordered `Dictionary` iteration in hot paths.  
4. **MCP tools** call application services, not MonoBehaviours directly.  
5. Run `npx gitnexus impact --repo cmano-clone` before changing public API on `DelegationOrchestrator`, `IRoeFilter`, `DecisionLog`.

## Technical Requirements Baseline (partial)

Extracted from requirements **13–20** + GDD `policy-roe-emcon-wra.md` | **34** TRs tracked at MVP

| Req ID | System | Requirement | Owner module |
|--------|--------|-------------|--------------|
| TR-policy-001..006 | Policy | Inheritance, snapshot, abort reasons | Sim.Policy |
| TR-engage-001..004 | Engagement | Unified pipeline, DLZ | Sim.Engage |
| TR-sensor-001..003 | Sensors | Contact FSM, deterministic detect | Sim.Sensors |
| TR-log-001..003 | Order log | Schema, replay hash | Delegation → Sim.Log |
| TR-ui-001..002 | C2 UI | Panels, delegation overlay | Unity.UI |

Full matrix: expand as each GDD is approved (`/create-architecture` continuation).

## GitNexus Code Intelligence (2026-05-29)

| Symbol | Upstream risk | Notes |
|--------|---------------|-------|
| `IRoeFilter` | **HIGH** | PassthroughRoeFilter, AutonomyGate, Orchestrator, Bridge, ReplayGoldenTests |
| `DelegationOrchestrator` | **MEDIUM** | Bridge, all orchestration tests |
| `DecisionLog` | **LOW** | Extend for order log schema |

**Processes:** `RunTick → ApplyOrder`, `ConfigureSimulationMode → AgentController`, `Tick → PerceivedState`.

**Indexed (2026-05-29 reanalyze):** `ProjectAegis.Sim` — `SimTickRunner`, `IPolicyEvaluator`, `SeededRng` (no upstream callers yet). `IRoeFilter` remains **HIGH** until orchestrator migrates.

## ADR Index

Index refreshed **2026-12-24** (Stage 1B HOTL ADR suite, docs-only). Status values below mirror each ADR file on this branch. ADR status changes must use a separate docs-only PR — see [README.md](README.md). ADR-034–038 and ADR-040 are **Proposed**. ADR-039 is **Proposed — NEEDS_OWNER + legal counsel**. ADR-012 canonical path is now in this folder. S41-03 is indexed as a debt note, not a numbered ADR.

| ADR | Title | Status |
|-----|-------|--------|
| [ADR-001](adr-001-sim-assembly-boundary.md) | Simulation vs Delegation assembly boundary | **Accepted** |
| [ADR-002](adr-002-policy-evaluator.md) | IPolicyEvaluator replaces IRoeFilter | **Accepted** |
| [ADR-003](adr-003-order-log-schema.md) | Unified order log schema | **Accepted** |
| [ADR-004](adr-004-tick-pipeline-order.md) | Deterministic tick pipeline ordering | **Accepted** |
| [ADR-005](adr-005-dots-sim-core.md) | DOTS/ECS for world state | **Superseded** (2026-07-07) |
| [ADR-006](adr-006-data-layer-boundary.md) | ProjectAegis.Data boundary, snapshots, write gate | **Accepted** |
| [ADR-007](adr-007-c2-map-presentation.md) | C2 map presentation (phased globe) | **Accepted** |
| [ADR-008](adr-008-mission-editor-validation-engine.md) | Mission editor deterministic validation | **Accepted** |
| [ADR-009](adr-009-combat-domain-validators.md) | Combat domain validators & damage order | **Accepted** (S26-09 stubs) |
| [ADR-010](adr-010-headless-first-command-driven-ui.md) | Headless-first command-driven UI | **Accepted** |
| [ADR-011](adr-011-platform-editor-excel-roundtrip.md) | Platform Editor — Excel round-trip on the write gate | **Accepted** |
| [ADR-012](adr-012-defer-toe-orbat-builder-requirement.md) | Defer formal requirements for a dedicated TO&E / ORBAT builder (relocated 2026-12-24; old path `docs/adr/adr-0012-…` redirects) | **Accepted** |
| [ADR-013](adr-013-cmo-scenario-import-policy.md) | CMO scenario import — legal/policy stance | **Proposed** |
| [ADR-014](adr-014-lua-compatibility-scope.md) | Lua compatibility scope — typed DSL first | **Accepted** |
| [ADR-015](adr-015-agent-authored-scenario-transparency.md) | Agent-authored scenario transparency labeling | **Accepted** |
| [ADR-016](adr-016-event-graph-complexity-caps.md) | Event-graph complexity caps | **Accepted** |
| [ADR-017](adr-017-editor-topology-client-vs-scenario-lab.md) | Editor topology — client vs scenario lab | **Accepted** |
| [ADR-018](adr-018-sensor-side-picture-datalink.md) | Sensor side picture & datalink sharing | **Accepted** |
| [ADR-019](adr-019-agentic-aar-readonly-order-log.md) | Agentic AAR — read-only order log boundary | **Accepted** |
| [ADR-020](adr-020-logistics-fuel-model.md) | Deterministic fuel burn model | **Accepted** |
| [ADR-021](adr-021-mission-timeline-runtime.md) | Mission timeline & contact-trigger runtime | **Accepted** |
| [ADR-022](adr-022-target-os-and-cpu-architectures.md) | Target OS and CPU architectures (v1) | **Accepted** |
| [ADR-023](adr-023-descope-lethal-autonomy-phase-optin.md) | De-scope lethal autonomy phase opt-in (HOL-04) | **Deferred** (2026-11-16; revisit 2027-01-15) |
| [ADR-024](adr-024-descope-balance-critical-gate.md) | De-scope balance-critical catalog gate | **Deferred** (2026-11-16; revisit 2027-01-15) |
| [ADR-025](adr-025-tl5-black-project-alignment.md) | TL5 / black-project mode alignment | **Deferred** (2026-11-16; revisit 2027-01-15) |
| [ADR-026](adr-026-descope-nationality-cec-gate.md) | De-scope runtime nationality CEC validation | **Deferred** (2026-11-16; revisit 2027-01-15) |
| [ADR-027](adr-027-unity-editor-mcp-stack.md) | Unity Editor MCP stack (Ivan Murzak) | **Accepted** |
| [ADR-028](adr-028-content-pipeline-addressables.md) | H5 content pipeline — Addressables (local) | **Accepted** |
| [ADR-029](adr-029-h6-save-resume.md) | H6 save/resume vs DelegationBridge / SimulationSession | **Accepted** |
| [ADR-030](adr-030-ai-host-boundary.md) | AI host boundary — assemblies, egress, envelope | **Accepted** |
| [ADR-031](adr-031-one-ci-system-github-actions-hosted.md) | One CI system: GitHub Actions hosted; Buildkite retired after parity | **Proposed** |
| [ADR-032](adr-032-headless-nunit-5-unity-bundled-nunit.md) | Headless tests on NUnit 5; Unity keeps bundled NUnit | **Accepted** |
| [ADR-033](adr-033-large-file-split-and-delegation-namespace-cycles.md) | Large-file split and Delegation namespace cycles | **Proposed** |
| [ADR-034](adr-034-diff-based-risk-tiered-change-authority.md) | Diff-based risk-tiered change authority | **Proposed** |
| [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md) | CLI command registry and shared-file splits | **Proposed** |
| [ADR-036](adr-036-commit-bound-evidence-and-batched-acceptance.md) | Commit-bound evidence and batched acceptance | **Proposed** |
| [ADR-037](adr-037-architecture-fitness-checks-as-required-ci-gates.md) | Architecture fitness checks as required CI gates | **Proposed** |
| [ADR-038](adr-038-forge-of-record-branch-lifetime-and-stack-rules.md) | Forge of record, branch lifetime, and stack rules | **Proposed** |
| [ADR-039](adr-039-catalog-source-and-clean-room-policy.md) | Catalog source and clean-room policy (placeholder; no legal finding) | **Proposed — NEEDS_OWNER + legal counsel** |
| [ADR-040](adr-040-decision-conflict-management-and-wave-parallelization.md) | Decision: conflict management, deconfliction, wave parallelization | **Proposed** |
| [SimulationSession frozen hub](adr-simulation-session-frozen-hub-spirit1-2026-06-20.md) | SimulationSession frozen-hub addendum (Spirit 1); "through Release v1.0" end-date retired 2026-12-24; freeze still in force | Addendum |
| [S41-03 debt note](../adr/s41-structural-debt-decision-telemetry-osint.md) | Structural-debt characterization (Decision / Telemetry / Osint). Not a numbered ADR | Debt note |

## Engine Note

`/setup-engine` should pin Unity version under `docs/engine-reference/unity/` before implementation. Architecture uses managed pure C# / .NET 11 headless-first sim (ADR-005 DOTS/ECS superseded 2026-07-07; doc 08 §4).

## Traceability

- Requirements: `Game-Requirements/Game-Requirements-Index.md`  
- Systems: `design/gdd/systems-index.md`  
- Impact: `docs/requirements/impact-sim-c2-requirements-2026-05-29.md`  
- Delegation spec: `docs/superpowers/specs/2026-05-28-agent-delegation-framework-design.md`

## Next Steps

1. ~~Accept ADR-001..005~~ — done 2026-05-29.  
2. ~~Scaffold `ProjectAegis.Sim`~~ — done.  
3. ~~Wire `DelegationOrchestrator` → `IPolicyEvaluator`~~ — done ([wiring note](wiring-delegation-sim-2026-05-29.md)).  
4. Implement detection tick in `ProjectAegis.Sim.Sensors` per sensor GDD.
