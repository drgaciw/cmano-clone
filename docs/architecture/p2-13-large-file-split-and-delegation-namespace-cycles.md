# P2-13 plan — large-file split and Delegation namespace cycles

Analysis only. Rebased onto `main` `63fa9b10e32a022e3f92de62a6f43b065d55d687` (2026-12-07, #908). The 2026-11-20 draft was against `99a4d6e4be82dcf1bbce372caa47abef150f2b9b` (#879). No source edit is authorized by this plan.

Companion ADR (Status **Proposed**): [adr-033-large-file-split-and-delegation-namespace-cycles.md](adr-033-large-file-split-and-delegation-namespace-cycles.md).

Behavior that would change sim output is not a step. It is listed in [p2-13-behavior-changes-for-feature.md](p2-13-behavior-changes-for-feature.md).

## Decision log

Relayed by Projects Manager (not drg's own words in the drafting chat):

- 2026-12-07, 3:53 PM CT: "Have the P2-13 plan propose the SimulationSession partial-class split itself (S1–S8), each step still NEEDS_OWNER by PR."
- Earlier on 2026-12-07: "Yes, make the C6/C7 DelegationOrchestrator steps NEEDS_OWNER."

ADR-033 proposes S1–S8. That proposal does not depend on any other ADR. [ADR-031](adr-031-one-ci-system-github-actions-hosted.md) is unrelated: it is the one-CI proposal (PR #888, still **Proposed**). ADR-032 is the accepted NUnit 5 decision and is also unrelated. ADR-012 lives in `docs/adr/` ([adr-0012-defer-toe-orbat-builder-requirement.md](../adr/adr-0012-defer-toe-orbat-builder-requirement.md), Accepted 2026-06-20) and is not reused, so this decision is numbered 033.

Each of S1–S8 is **NEEDS_OWNER**. No `SimulationSession` source change lands in any pull request until drg approves that step's PR by number. C6 and C7 stay **NEEDS_OWNER**: drg names each of those PRs before it starts. An empty diff on `SimulationSession.cs` and `DelegationBridge.cs` is still required on C6 and C7. It does not clear the flag. S0 and C1–C5 are not **NEEDS_OWNER**.

## What changed between the draft and this rebase

`SimulationSession.cs` is byte-identical to the draft SHA. It is still one `sealed class` at 1,072 physical lines. It is not a partial. This plan proposes that split as S1–S8. The only session files those steps may create are the nine names in [Boundaries](#boundaries). A session change outside that set is not a step.

`DelegationBridge.Tick` (`DelegationBridge.cs` lines 130–165) and `CatalogWriteGate` are not steps. A compile that forces a line into either file stops the PR. That line is not added as a step.

`DelegationOrchestrator.cs` gained seven lines since the draft (`IsPlayerCommandTarget`, `SetPlayerCommandTargets`). Citations below use the new lines. Other signature files cited here are unchanged since `99a4d6e4`.

## How size was measured

Physical lines are `splitlines` counts on `63fa9b10`. Code lines skip blanks, `//` comments, and `/* */` blocks. Scope is `src/**/*.cs` excluding `bin/`, `obj/`, and paths containing `.Tests`. This matches the review's 1,072 for `SimulationSession.cs`.

GitNexus impact was not run. This plan edits no symbols. The frozen-hub addendum's CRITICAL / 68-symbol figure is from 2026-06-05 and is not reused as a current blast radius.

## Ranked source files

`SimulationSession.cs` is the first file this plan will split. It is fifth by size. The four files above it are listed so the ranking stays honest.

| Rank | Physical | Code | File | This plan |
|------|----------|------|------|-----------|
| 1 | 2667 | 2404 | `src/ProjectAegis.Data/WriteGate/CatalogWriteGate.cs` | Not a step. Extend-only, owner-only writes |
| 2 | 1418 | 1268 | `src/ProjectAegis.MissionEditor.Cli/Program.cs` | Later. CLI composition, outside DRG-775 |
| 3 | 1264 | 1100 | `src/ProjectAegis.Data/Catalog/SqliteCatalogReader.cs` | Later. Was 1,189 / rank 4 at `99a4d6e4` |
| 4 | 1263 | 1063 | `src/ProjectAegis.Data/Scenario/Authoring/ScenarioDocumentEditor.cs` | Later |
| 5 | 1072 | 869 | `src/ProjectAegis.Delegation/Orchestration/SimulationSession.cs` | First split. ADR-033 proposes S1–S8. Each step **NEEDS_OWNER** |
| 6 | 994 | 827 | `src/ProjectAegis.Data/Import/CmoMarkdownImporter.cs` | Later |
| 7 | 835 | 726 | `src/ProjectAegis.Delegation.UnityAdapter/Baltic/BalticReplayHarness.cs` | Not a step. Harness order is part of replay evidence |
| 8 | 804 | 687 | `src/ProjectAegis.Data/Catalog/CatalogSeedBootstrap.cs` | Later. Was 771 / 664 at `99a4d6e4` |
| 9 | 769 | 615 | `src/ProjectAegis.Sim/Swarm/SwarmController.cs` | Later. Sim has its own 7-node SCC, out of scope |
| 10 | 761 | 648 | `src/ProjectAegis.Delegation/Projection/ContactCueProjection.cs` | Later. Not a cycle-cut file |
| 11 | 757 | 622 | `src/ProjectAegis.Delegation/Projection/AllocationPlanProjection.cs` | Touched only by cycle step C5 (the `WeaponRecommendation` signature). No file split |
| 12 | 673 | 579 | `src/ProjectAegis.Data/Platform/PlatformWorkbookImporter.cs` | Later |
| 13 | 668 | 524 | `src/ProjectAegis.Delegation.UnityAdapter/Presentation/ContactCombatCardProjection.cs` | Later |
| 14 | 654 | 498 | `src/ProjectAegis.Delegation/Orchestration/DelegationOrchestrator.cs` | No split. C6 and C7 update usings and field types only. Both **NEEDS_OWNER** |
| 15 | 631 | 527 | `src/ProjectAegis.Delegation/Projection/KillChainContactStateProjection.cs` | Later. Stays the snapshot side of SCC B |
| 16 | 631 | 545 | `src/ProjectAegis.Sim/Scenario/ScenarioPolicyJsonLoader.cs` | Later. Tie on physical lines with rank 15 |

`DelegationBridge.cs` is outside this table. Its `Tick` method (lines 130–165) is not a step.

## SimulationSession responsibilities

One `sealed class` in `ProjectAegis.Delegation.Orchestration`, plus `IUnitPositionSource` in the same file. Line numbers match `63fa9b10` and the draft SHA, because the file did not change. `DelegationBridge.Tick` calls `Session.Tick` (line 139) and then dispatches orders whose kind is not `Engage`.

| Group | Lines | What it owns |
|-------|-------|----------------|
| Position-source contract | 27–34 | `IUnitPositionSource` |
| Composition and factories | 39–133, 669–689 | Constructors, `BindMvpEngagement`, `BindMvpEngagementForScenario`, `CreateWithMvpEngagement` |
| Phase and clock passthrough | 135–145, 153–157, 253–263 | `Phase`, replay viewer, `BeginExecution`, pause/resume passthrough, acceleration factor, `ExternallyScheduledSteps` |
| Watch and approval pause | 147–151, 159–251 | `WatchQueue`, `WatchPauseGate`, `TryResumeSim`, deferred approval pause, `ReportWatchAttention`, contact transitions, own-side loss |
| Tick script | 265–397 | `Tick`, `TickHeadless`, `RunExecutingTick`. Order is the ADR-004 surface. Stays in the primary file |
| Logistics air/boat | 399–471 | Launch / abort / recover orders, `AirOps` / `BoatOps` maps |
| Weapons-tight surfacing | 473–507 | `SurfaceRoePolicyDeniedEngagements` writes engagement abort rows |
| Catalog damage and BDA | 509–580, 753–763 | `ApplyCatalogDamageHotTick`, `ApplyBdaContactLifecycleHotTick`, withdraw trials |
| Engagement and ordnance log | 582–667, 732, 1007–1043 | Result rows, magazine deltas, outcome rows, kills, ordnance bands |
| Comms-grid feed | 695–728 | `CommsGrid` facade, `ReportCommsGridPositions`, `EvaluateOffGrid` |
| Held collaborators | 691–767, 904–915 | Engage world, magazines, fuel, spoof callback, salvo override, range callbacks, damage tracker, BDA registry |
| Fire-control read model | 769–902 | `HasFireControlTrack`, magazine rounds, `ReadAuthoritySnapshot` (DRG-414). Read-only |
| Engage priming and victim | 917–1072 | `PrimeEngageWorld`, `ResolveEngageVictim` (a red shooter resolves to the blue contact, default `u1`; any other shooter resolves to the preferred hostile, then the primary hostile, then `hostile-1`) |

`RunExecutingTick` order, which partials must not reorder:

1. `RecordObservedFireControl`
2. `Orchestrator.Tick` with approval auto-pause deferred
3. `ReportCommsGridPositions`
4. If the clock is paused and the call is not headless: surface weapons-tight denials and return
5. Filter executed orders to `OrderKind.Engage`
6. If `CommsStateProjection.BlocksNewEngagement`: append `FireAbortReason.CommsDenied` and do not enqueue
7. `SwarmSalvoDeconfliction.Allocate`
8. `PrimeEngageWorld` and `Sim.EnqueueEngagement`
9. `Sim.TickOnce` (`HeadlessBatch` or `RealTime`)
10. `LogEngagementResults`
11. `SurfaceRoePolicyDeniedEngagements`
12. `ApplyCatalogDamageHotTick` (lost BDA targets call `ReportOwnSideLoss`)
13. Extra `TickOnce` for acceleration, unless `ExternallyScheduledSteps`
14. `AdvanceLogisticsFsms`
15. Pause if an approval was queued during the deferred window

## Boundaries

**Chosen: partial classes, same CLR type.** Each partial file is one merge. Public members stay on `SimulationSession`. The tick script stays in `SimulationSession.cs` and calls the same private methods.

Closed file set. These names are the whole split. A file that is not in this table is not a session step.

| File | Contents |
|------|----------|
| `IUnitPositionSource.cs` | The interface only. Same namespace |
| `SimulationSession.cs` | Factories, held state, tick script |
| `SimulationSession.Watch.cs` | Watch queue, pause gate, approval deferral, contact/loss reports |
| `SimulationSession.Logistics.cs` | Air and boat order application |
| `SimulationSession.CommsFeed.cs` | Position feed and `EvaluateOffGrid` |
| `SimulationSession.ReadModel.cs` | Fire-control, magazine, authority snapshot |
| `SimulationSession.EngageLog.cs` | Result logging, weapons-tight rows, ordnance bands |
| `SimulationSession.Damage.cs` | Catalog damage and BDA lifecycle |
| `SimulationSession.Prime.cs` | `PrimeEngageWorld` and `ResolveEngageVictim` |

**Not a step: extracted collaborators.** A new type that `RunExecutingTick` calls would edit `SimulationSession.cs` outside a textual move into the table above. The frozen-hub suggestion of `IEngagementTickStep` is rejected for this lane because a step list can change order. It is recorded in ADR-033 and in the Feature list. It is not scheduled.

## Gate R

Every step below, including test-only S0, merges only when items 1–7 hold. Item 8 applies to session steps S1–S8:

1. `dotnet test src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj --filter ReplayGoldenSuiteTests` is 6/6. `ReplayGoldenRegressionCatalog.All` is six cases.
2. Baltic production world hash stays `17144800277401907079` (pinned in `PlayDelegationGoldenPathTests`, `PlayEntryGoldenPathSmokeTests`, `SymbologyProfileSwitchHashSafetyTests`, `BalticCombatDomainsPolicyTests`, `CombatDomainsSmokePolicyTests`).
3. The diff does not touch `tests/regression/replay-golden-*`.
4. `dotnet build ProjectAegis.sln` is 0 warnings. `dotnet test ProjectAegis.sln` is 0 failures, at or above `production/test-floor.json`.
5. The tests named on that step are green.
6. Cycle steps: `NamespaceSccBaselineTests` is green, the actual Delegation SCC is a subset of `namespace-scc-baseline.json`, and the diffs of `SimulationSession.cs` and `DelegationBridge.cs` are empty.
7. Session partials: `RunExecutingTick` order above is unchanged, and the new file is one of the nine names.
8. Before any change to `SimulationSession` or its public orchestration contract (session steps S1–S8, including S1's `SimulationSession.cs` edit): run `gitnexus impact` (upstream) on `SimulationSession` before the edit and cite the output in the PR description, per the frozen-hub addendum ([adr-simulation-session-frozen-hub-spirit1-2026-06-20.md](adr-simulation-session-frozen-hub-spirit1-2026-06-20.md) L16, L17, and L24: Decision items 1–2 and Operational). drg's approval of the PR by number is the explicit approval the addendum requires when risk is HIGH or CRITICAL.

## Session steps

Each step merges alone. "Tests before" must already be in the tree and green, or the step says to add them first in a test-only PR. A test-only PR does not edit `SimulationSession` and is not **NEEDS_OWNER**.

S1–S8 are the partial-class split this plan proposes. Each is **NEEDS_OWNER**. No `SimulationSession` source change lands in any pull request until drg approves that step's PR by number.

### S0 — characterization, test only

Add `SimulationSessionTickOrderCharacterizationTests` (new test file, no production edit). One scripted engage tick records, in order:

- order-log entry kinds for that tick (engagement, magazine, outcome, ordnance, platform damage when the fixture produces them)
- whether a weapons-tight denial becomes an engagement abort row
- whether a comms-denied engage becomes a policy denial and does not enqueue
- pause flag after an approval enqueued inside `Orchestrator.Tick` (`ExternallyScheduledSteps` true)
- air-ops phase after `LaunchAircraft`
- victim id for a red shooter and a blue shooter on the Baltic v3 defaults

**Not NEEDS_OWNER.** Risk: none (tests only). Prerequisite for S6, S7, and S8. S1–S5 can land on the tests named in those steps before S0 exists. S0 still lands before any engage, damage, or prime move.

Verification gate: Gate R.

### S1 — move `IUnitPositionSource` to its own file

Same namespace, same members. Delete the interface from `SimulationSession.cs`. The new file is `IUnitPositionSource.cs` from the closed set.

- Tests before: `SimulationSessionCommsGridPositionFeedTests` (`Last_report_freezes_while_off_grid_and_resumes_after_OnGrid`, `Positions_are_read_in_unit_id_ordinal_order`, `Null_source_is_a_no_op`, `Position_feed_does_not_change_comms_grid_hash`).
- Risk: Low. **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S2 — partial `SimulationSession.Watch.cs`

Move watch fields, `TryResumeSim`, `WireApprovalQueueAutoPause`, `ReportWatchAttention`, `ReportContactTransitions`, `ReportOwnSideLoss`. Do not move `Tick` or `RunExecutingTick`.

- Tests before: `SimulationSessionWatchAttentionTests`, `SimulationSessionWatchEmitTests`, `ApprovalAutoPauseCompatibilityTests`, `ExternalStepSessionTests`, `WatchAttentionEmitFactoryTests`, `WatchAttentionQueueTests`.
- Risk: Low if the move is textual. Sensitivity: Medium (`_deferApprovalAutoPause` / `_approvalPauseAfterTick` stay neighbors of the tick script's try/finally). **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S3 — partial `SimulationSession.Logistics.cs`

Move `AdvanceLogisticsFsms`, `ProcessLogisticsOrders`, and the `Ensure*` helpers.

- Tests before: `SimulationSessionLogisticsFsmTests` (prep advance, launch, not-ready refusal, boat launch, same-seed snapshot).
- Risk: Low. **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S4 — partial `SimulationSession.CommsFeed.cs`

Move `ReportCommsGridPositions`, the `CommsGrid` facade, `EvaluateOffGrid`, `PositionSource`.

- Tests before: `SimulationSessionCommsGridPositionFeedTests`, `BalticReplayHarnessCommsTests`.
- Risk: Low. **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S5 — partial `SimulationSession.ReadModel.cs`

Move `RecordObservedFireControl`, `HasFireControlTrack`, `TryGetRegisteredMagazineRounds`, `ReadAuthoritySnapshot`, `ResolveShooterRoe`, `DecisionLogContainsContact`, `FireControlRequest`. These methods stay read-only. `RecordObservedFireControl` remains the first call in the tick script.

- Tests before: `SliceATargetabilityProductionCompositionTests`, `CatalogMagazineReadinessEngageTests`. Add a direct test if none asserts `HasFireControlTrack` false when the contact is absent from `DecisionLog.ContactChanges` (the method is lines 793–821 on this SHA; the draft cited 787–820).
- Risk: Low for a textual move. Sensitivity: Medium (DRG-414 read lane). **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S6 — partial `SimulationSession.EngageLog.cs`

Move `LogEngagementResults`, `SurfaceRoePolicyDeniedEngagements`, `MaybeEmitOrdnanceStateChange`, `_lastOrdnanceBand`. Requires S0 green.

- Tests before: S0; `SimulationSessionTests.Tick_logs_engagement_when_resolver_launches`; `SimulationSessionClockControlsTests.Tick_with_acceleration_still_logs_engagement_results`; `OrdnanceStateChangeOrderLogTests`; `BalticReplayHarnessPolicyEngageTests`; `ReplayGoldenBalticEngageTests`; `ReplayGoldenBalticMagazineTests`; `EngagementOrderLogContractTests`.
- Risk: Low for a textual move. Sensitivity: High (abort codes, salvo size, magazine delta of `-salvoSize`, kill marking). **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S7 — partial `SimulationSession.Damage.cs`

Move `ApplyCatalogDamageHotTick`, `ApplyBdaContactLifecycleHotTick`, `BindCatalogWithdrawTrials`. Requires S0 green. The call from the tick script stays where it is (after weapons-tight surfacing, before extra acceleration steps).

- Tests before: S0; `CatalogDamageHotTickEngageTests`; `CatalogDamageWithdrawEngageTests`; `BalticReplayHarnessDamageWithdrawTests`; `BalticReplayHarnessBdaLifecycleTests`; `BalticReplayHarnessHotTickHitTests`.
- Risk: Low for a textual move. Sensitivity: High (platform-damage rows and own-side watch loss). **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S8 — partial `SimulationSession.Prime.cs`

Move `PrimeEngageWorld` and both `ResolveEngageVictim` overloads. Requires S0 green. Default victim ids (`u1`, `hostile-1`) stay in the moved method, unchanged.

- Tests before: S0; `SimulationSessionMvpTests`; `UnitReadinessEngageTests`; `CatalogPhaseBReadinessEngageTests`; `CatalogMagazineReadinessEngageTests`; `BalticReplayHarnessEmconTests`; `BalticReplayHarnessFuelTests`; `BalticReplayHarnessSpoofTests`; `BalticReplayHarnessReadinessPolicyTests`; `BalticReplayHarnessV3UcavTests`.
- Risk: Low for a textual move. Sensitivity: High (range, EMCON, bingo, spoof, salvo override, catalog mobility). **NEEDS_OWNER.** No `SimulationSession` source change lands until drg approves this step's PR by number.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched.

### S9 — leave the tick script and factories

No further session edit in this plan. `Tick`, `TickHeadless`, `RunExecutingTick`, and the `Bind*` / `Create*` factories stay in `SimulationSession.cs`. This is a bound, not a PR.

Collaborator extractions are not steps. Any of them would leave the closed file set.

`DelegationBridge.Tick` is not a session step.

## Delegation namespace cycles

Authority: PE metadata signatures, same rules as `NamespaceSccAnalyzer`. Bodies, locals, and attributes are not edges.

The baseline at `46985f6c` (#877) is still the pin, and it still lists these three components. The 2026-11-20 walk matched it (856 intra-assembly edges, 156 inside the three cycles, 13 elementary cycles, 26 namespace edges). This rebase did not rebuild the DLL. It re-checked membership and the cited files. Every cited file except `DelegationOrchestrator.cs` is identical to `99a4d6e4`. The orchestrator addition is one more Orchestration → Targets signature (`SetPlayerCommandTargets(IEnumerable<ICommandableTarget>)`), which is a forward edge the cuts already leave in place. Each cycle PR re-runs the signature walk and stops if the actual SCC is not a subset of the baseline.

| Assembly | Multi-node SCCs | Namespaces inside them |
|----------|-----------------|------------------------|
| `ProjectAegis.Delegation` | **3** | **16** |
| `ProjectAegis.Data` | 1 | 7 (`Agents`, `Catalog`, `Platform`, `Scenario.Authoring`, `Snapshots`, `Validation`, `WriteGate`) |
| `ProjectAegis.Sim` | 1 | 7 (`Core`, `Engage`, `Policy`, `Scenario`, `Sensors`, `Swarm`, `Swarm.Expend`) |
| `ProjectAegis.Delegation.UnityAdapter` | 1 | 2 (`CommandReview`, `Presentation`) |

Data, Sim, and UnityAdapter cycles are out of scope.

### SCC A — decision kernel (6 namespaces, 4 cycles, 9 namespace edges, 29 signatures)

Members: `Delegation.Attention`, `Comms`, `Decision`, `Hindsight`, `Sim`, `Trust`.

Elementary cycles:

1. `Attention → Sim → Decision → Attention`
2. `Comms → Decision → Comms`
3. `Decision → Hindsight → Decision`
4. `Decision → Hindsight → Trust → Decision`

Namespace edges (signature counts from the 2026-11-20 walk; cited files unchanged):

| Edge | Signatures | Representative |
|------|------------|----------------|
| Attention → Sim | 1 | `AttentionCalculator.Evaluate` → `ObservedState` at `Attention/AttentionCalculator.cs:10` |
| Sim → Decision | 5 | `CatalogDamageHotTickTracker` / `CatalogDamageHotTickTickResult` → `PlatformDamageChangeRecord` at `Sim/CatalogDamageHotTickTracker.cs:67,95,111` |
| Decision → Attention | 1 | `DecisionPipeline.Choose` → `AttentionEvaluation` at `Decision/DecisionPipeline.cs:13` |
| Comms → Decision | 1 | `CommsTimelineSimulator.Drain` → `CommsStateChangeRecord` at `Comms/CommsTimelineSimulator.cs:27,29` |
| Decision → Comms | 8 | `CommsStateChangeRecord` → `CommsState` at `Decision/CommsStateChangeRecord.cs:11,12` |
| Decision → Hindsight | 3 | `DecisionLog.HindsightHook` → `IHindsightOrderLogHook` at `Decision/DecisionLog.cs:11` |
| Hindsight → Decision | 7 | `IHindsightOrderLogHook.OnAppended` → `OrderLogEntry` at `Hindsight/IHindsightOrderLogHook.cs:9` |
| Hindsight → Trust | 2 | `HindsightIntegration.cs:45`, `HindsightSessionFinalizer.cs:25` → `TrustSignal` |
| Trust → Decision | 1 | `TrustSignalEmitter.EmitFromSession` → `DecisionLog` at `Trust/TrustSignalEmitter.cs:8` |

Cuts (the thin side):

- Remove Decision → Hindsight by moving the hook interface next to `DecisionLog` (C1). Hindsight → Decision stays.
- Remove Comms → Decision by moving `CommsStateChangeRecord` into `Comms` (C2). `DecisionLog`'s list of that record becomes the one-way Decision → Comms edge.
- Remove Attention → Sim by narrowing `Evaluate`'s parameter (C3). Do not move `ObservedState` (it is on `SimulationSession.Tick` at lines 265, 282, 293). Do not move `PlatformDamageChangeRecord` (`SimulationSession.cs` line 551 names it). Both of those moves would edit the hub and are not steps.

### SCC B — read-model lattice (5 namespaces, 4 cycles, 8 namespace edges, 72 signatures)

Members: `Delegation.CombatEvents`, `Projection`, `SensorToShooter`, `TargetabilityAccept`, `ThreatAssessment`.

Elementary cycles:

1. `CombatEvents → TargetabilityAccept → SensorToShooter → Projection → CombatEvents`
2. `CombatEvents → TargetabilityAccept → Projection → CombatEvents`
3. `CombatEvents → Projection → CombatEvents`
4. `Projection → ThreatAssessment → Projection`

Namespace edges (cited files unchanged since the draft):

| Edge | Signatures | Representative |
|------|------------|----------------|
| Projection → CombatEvents | 2 | `CombatVfxProjection.Project` → `CombatEventSnapshot` at `Projection/CombatVfxProjection.cs:8,28,39` |
| CombatEvents → Projection | 8 | `CombatEngageAssessInput.Preview` → `EngagePreview` at `CombatEvents/CombatEventTypes.cs:31` |
| CombatEvents → TargetabilityAccept | 16 | `CombatEventLogProjection.Build` → `TargetabilityAcceptSnapshot` at `CombatEvents/CombatEventLogProjection.cs:26` |
| TargetabilityAccept → SensorToShooter | 15 | `TargetabilityAcceptProjection.Project` → `ISensorToShooterShooterSource` / `SensorToShooterSnapshot` at `TargetabilityAccept/TargetabilityAcceptProjection.cs:23,58` |
| TargetabilityAccept → Projection | 13 | `TargetabilityAcceptProjection` → `ContactProvenanceSnapshot` / `ContactProvenanceState` at `TargetabilityAcceptProjection.cs:22,57,101` |
| SensorToShooter → Projection | 9 | `SensorToShooterProjection` → `KillChainContactState` / `IKillChainFireControlSource` at `SensorToShooter/SensorToShooterProjection.cs:18,40,105` |
| Projection → ThreatAssessment | 5 | `AllocationPlanAllocation.Recommendation` → `WeaponRecommendation` at `Projection/AllocationPlanProjection.cs:705` |
| ThreatAssessment → Projection | 4 | `ThreatAssessmentProjection` methods take `EngagePreview` at `ThreatAssessment/ThreatAssessmentProjection.cs:157,198,287,343` |

Cuts:

- Remove Projection → CombatEvents by moving the static class only (C4). That single cut breaks elementary cycles 1–3.
- Remove Projection → ThreatAssessment by moving `WeaponRecommendation` to a leaf (C5). That breaks cycle 4.

The long chain CombatEvents → TargetabilityAccept → SensorToShooter → Projection becomes a path into Projection. No further cuts.

### SCC C — command kernel (5 namespaces, 5 cycles, 9 namespace edges, 55 signatures)

Members: `Delegation.Controllers`, `Groups`, `Orchestration`, `Targets`, `Watch`.

Elementary cycles:

1. `Controllers → Orchestration → Controllers`
2. `Controllers → Orchestration → Groups → Targets → Controllers`
3. `Controllers → Orchestration → Targets → Controllers`
4. `Groups → Orchestration → Groups`
5. `Orchestration → Watch → Orchestration`

Namespace edges. Orchestrator line numbers are the `63fa9b10` lines. The draft's 48, 202, 221, 223, and 461 moved when the seven lines were inserted.

| Edge | Signatures | Representative |
|------|------------|----------------|
| Controllers → Orchestration | 2 | `AgentController.TryDecide` → `AutonomyGate`, `PendingApprovalQueue` at `Controllers/AgentController.cs:103,105` |
| Orchestration → Controllers | 9 | `DelegationOrchestrator.CreateAgent` → `AgentController` at `Orchestration/DelegationOrchestrator.cs:230`; `DescribeActiveController` → `ControllerSlot` at line 468; `OverrideService.TakeDirectControl` → `HumanController` at `Orchestration/OverrideService.cs:8` |
| Groups → Orchestration | 2 | `DetachRejoinService._overrideService` → `OverrideService` at `Groups/DetachRejoinService.cs:9,11` |
| Orchestration → Groups | 1 | `DelegationOrchestrator._detachRejoinService` → `DetachRejoinService` at `Orchestration/DelegationOrchestrator.cs:25,49` |
| Groups → Targets | 4 | `DetachRejoinService.Detach` / `Rejoin` → `GroupTarget`, `UnitTarget` at `Groups/DetachRejoinService.cs:14,22` |
| Orchestration → Targets | 17 on the 2026-11-20 walk, plus `SetPlayerCommandTargets` | `DelegationOrchestrator.Register` → `ICommandableTarget` at line 228 (field at line 20). `SetPlayerCommandTargets` also takes `ICommandableTarget`. None of these signatures are on `SimulationSession` |
| Targets → Controllers | 6 | `ICommandableTarget.Slot`, `UnitTarget.Slot`, `GroupTarget.Slot` → `ControllerSlot` |
| Orchestration → Watch | 7 | All on `SimulationSession`: `WatchQueue` line 147, `WatchPauseGate` line 149, `LastWatchPauseReason` line 151, `ReportWatchAttention(WatchAttentionEvent)` line 199 |
| Watch → Orchestration | 7 | All on `WatchAutoPauseGate` naming `PendingApprovalQueue` or `PendingApprovalEntry`: `Watch/WatchAutoPauseGate.cs:32,33,80,95,122,124,150,162,175` |

A pure minimum feedback arc set includes `Orchestration → Watch`, which is `SimulationSession`. This plan uses a different hitting set that breaks the same five cycles and does not edit the session file:

- Remove Controllers → Orchestration and Watch → Orchestration together, by moving the approval types out of `Orchestration` (C6). `Orchestration → Watch` stays.
- Remove Groups → Orchestration by moving `OverrideService` into `Groups` (C7).

`Orchestration → Targets` and `Targets → Controllers` stay. They do not cycle once Controllers no longer points at Orchestration.

`SimulationSession.cs` mentions `PendingApprovalQueue` only as a property name (lines 161 and 181: `Orchestrator.PendingApprovalQueue`). It does not declare the type. After the move, those lines still compile if the orchestrator property type moves with the class. The acceptance check is an empty diff on `SimulationSession.cs`.

## Cycle steps

Order is A, then B, then C. Steps inside one SCC merge in the listed order. They do not need to wait for session steps S1–S8.

Every cycle step re-runs the signature walk (or `NamespaceSccBaselineTests`) and stops if the actual SCC is not a subset of the baseline. Update `namespace-scc-baseline.json` in the same PR. `SimulationSession.cs` diff empty. `DelegationBridge.cs` diff empty. A forced edit of either file stops the PR. It does not become a new step.

C1–C5 are not **NEEDS_OWNER** while those two diffs stay empty. C6 and C7 are **NEEDS_OWNER** even when those diffs stay empty, because they edit `DelegationOrchestrator`.

### C1 — move `IHindsightOrderLogHook` into `Delegation.Decision`

Files: `Hindsight/IHindsightOrderLogHook.cs` changes namespace (or the interface moves beside `DecisionLog` and the old file is removed). `DecisionLog.cs` line 11 keeps the property and drops `using Hindsight`. Implementers take a using for Decision.

The interface already names `OrderLogEntry`. That edge stays Hindsight → Decision. Decision → Hindsight disappears. Cycles 3 and 4 in SCC A break. The hook does not affect append semantics or fingerprints.

- Tests before: `HindsightOrderLogHookTests`, `HindsightSessionFinalizerTests`, `ReplayGoldenTests`, `OrderLogReplayFingerprintSha256Tests` (the draft name `OrderLogReplayFingerprintTests` is `OrderLogReplayFingerprintSha256Tests` on this SHA).
- Risk: Low. Source-breaking for external implementers of the old namespace.
- **Not NEEDS_OWNER** while `SimulationSession.cs` and `DelegationBridge.cs` are untouched.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs.

### C2 — move `CommsStateChangeRecord` into `Delegation.Comms`

The record (`Decision/CommsStateChangeRecord.cs:6–13`) already stores `CommsState`. `CommsTimelineSimulator.Drain` returns it. After the move, Drain's signature is intra-Comms, so Comms → Decision disappears. `DecisionLog`'s `List<CommsStateChangeRecord>` becomes Decision → Comms, one way. Cycle 2 breaks.

Field shape stays: `SequenceId`, `SimTime`, `SimTick`, `NodeId`, `PreviousState`, `NewState`, `Reason`.

- Tests before: `CommsTimelineSimulatorTests`, `CommsStateProjectionTests`. Projection tests that construct the record update the using in the same PR (`UnitDetailProjectionTests`, `ContactCueProjectionTests`, `ContactProvenanceProjectionTests`, `TrackCustodyProjectionTests`, `IdentityClassProjectionTests`, `C2TopBarProjectionTests`). That is a mechanical using, not a behavior edit.
- Risk: Low. Source-breaking for the old namespace.
- **Not NEEDS_OWNER.** `SimulationSession` does not name this record.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs.

### C3 — narrow `AttentionCalculator.Evaluate`

Today (`Attention/AttentionCalculator.cs:7–15`) the signature takes `ObservedState` and reads only `state.ContactCount` and `state.ActiveEngagementCount`. Change the signature to take those two ints (or a readonly struct declared in `Delegation.Attention` with those two fields). Keep the formula:

- load = `contactCount * 0.5 + activeEngagementCount * 1.0 + memberCount * 0.25`
- slower when load > budget
- narrowed when load > budget * 1.25
- simpler when load > budget * 1.5

Caller: `AgentController.TryDecide` (`Controllers/AgentController.cs:112`) passes `state.ContactCount` and `state.ActiveEngagementCount`.

Attention → Sim disappears. Cycle 1 breaks. `ObservedState` stays in `Delegation.Sim`.

- Tests before: extend `AttentionTests` first, in a test-only commit, so the three thresholds and a zero-load case are pinned. Today `Overload_enables_all_degradation_flags_in_order` pins one overloaded point only. Then change the signature.
- Risk: Medium, only if the call site passes the wrong fields. The formula itself is not a refactor candidate. Changing a coefficient is Feature.
- **Not NEEDS_OWNER.** `SimulationSession` does not call `AttentionCalculator`.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs.

After C1–C3, SCC A has no multi-node component. Remaining one-way edges: Decision → Attention, Decision → Comms, Sim → Decision, Hindsight → Decision, Hindsight → Trust, Trust → Decision.

### C4 — move static `CombatVfxProjection` into `Delegation.CombatEvents`

`CombatVfxProjection.cs` declares the static class (line 11) and the records `CombatVfxFireLine` (156), `CombatVfxImpactMarker` (169), `CombatVfxFrame` (180). Split the file first:

- Records stay in `Delegation.Projection`.
- The static class moves to `Delegation.CombatEvents`. Its `Project` methods still take `CombatEventSnapshot` and return `CombatVfxFrame`.

Projection → CombatEvents disappears. Elementary cycles 1–3 in SCC B break. Hold constants (`FireLineHoldSeconds` 4.0, `ImpactHoldSeconds` 6.0) stay on the moved class, values unchanged.

- Tests before: `CombatVfxProjectionTests`.
- Cross-assembly using: `src/ProjectAegis.Delegation.UnityAdapter/Bridge/CombatVfxFrameBridge.cs` calls `CombatVfxProjection.Project` and must take the new namespace in the same PR.
- Risk: Low.
- **Not NEEDS_OWNER.**

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs.

### C5 — move `WeaponRecommendation` to leaf `Delegation.WeaponAdvice`

`AllocationPlanAllocation.Recommendation` (`AllocationPlanProjection.cs:705`) is the Projection → ThreatAssessment edge. `WeaponRecommendation` does not use `Delegation.Projection`. Neither do `WeaponRecommendationOutcome`, `ThreatRecommendationKind`, `ThreatRangeAssessment`, or `ThreatPolicyConstraints`. `ThreatAssessmentPosture` lives in `ThreatAssessmentInput.cs` (line 23) next to `ThreatAssessmentInput`.

Move into `ProjectAegis.Delegation.WeaponAdvice`:

- `WeaponRecommendation`
- `WeaponRecommendationOutcome`
- `ThreatRecommendationKind`
- `ThreatRangeAssessment`
- `ThreatPolicyConstraints`
- `ThreatAssessmentPosture` (split the enum out of `ThreatAssessmentInput.cs`; leave `ThreatAssessmentInput` in ThreatAssessment)

Precondition, checked with the same signature walk before the move: the moved set has zero signature edges into `Delegation.Projection`, `CombatEvents`, `SensorToShooter`, or `TargetabilityAccept`. If that check fails, stop. Do not invent a lossy substitute record. Send the field list to the Feature lane.

Projection → WeaponAdvice and ThreatAssessment → WeaponAdvice are one-way. ThreatAssessment → Projection (`EngagePreview`) stays. Cycle 4 breaks. SCC B is then a DAG into Projection.

- Tests before: `AllocationPlanProjectionTests` and the threat-assessment projection tests that construct `WeaponRecommendation`.
- Cross-assembly using: `src/ProjectAegis.Delegation.UnityAdapter/CommandReview/AdviceModels.cs` names `WeaponRecommendation` (`AdviceEvidenceSource.ThreatAssessment`, via `using ThreatAssessment;`) and must take the new namespace in the same PR.
- Risk: Medium, because the cluster is a wide record. Mitigation is moving every field with it.
- **Not NEEDS_OWNER.**

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs.

### C6 — leaf namespace `Delegation.Approval`

**NEEDS_OWNER.** drg names this PR before it starts. Relayed earlier on 2026-12-07: "Yes, make the C6/C7 DelegationOrchestrator steps NEEDS_OWNER."

Move, together, so `GateResult` and the queue stay in one namespace:

- `Orchestration/AutonomyGate.cs` (`AutonomyGate` and `GateResult`)
- `Orchestration/PendingApprovalQueue.cs` (`PendingApprovalQueue` and `PendingApprovalEntry` at line 104)

Signatures on these types, as read for the 2026-11-20 plan, use `Delegation.Core`, `Delegation.Roe`, and `ProjectAegis.Sim.Policy`. They do not name `DelegationOrchestrator` or `SimulationSession`. Re-run the signature walk in the PR. If either type gains an edge back to `Orchestration`, stop.

Updates in the same PR, and only these:

- `AgentController.TryDecide` (`AgentController.cs:103–105`) uses the new namespace. Controllers → Orchestration disappears.
- `WatchAutoPauseGate` uses the new namespace. Watch → Orchestration disappears.
- `DelegationOrchestrator` property and field types follow the move. The instances sit at lines 21 (`_autonomyGate`), 27 (`_pendingApprovalQueue`), and 209 (`PendingApprovalQueue`). That file is edited. `SimulationSession.cs` is not. `DelegationBridge.cs` is not.

`Orchestration → Watch` on `SimulationSession` stays and is now one-way. Cycles 1, 2, 3, and 5 in SCC C break.

- Tests before: `AutonomyGateTests`, `RoePolicyAdapterTests`, `PendingApprovalQueueTests`, `PendingApprovalProjectionTests`, `SimulationSessionPhaseTests.Manual_agent_tick_never_executes_order_without_player_approval`, `ApprovalAutoPauseCompatibilityTests`, `SimulationSessionWatchAttentionTests`.
- Risk: Low for verdicts and queue idempotency (duplicate `OrderId` still ignored). Medium for the orchestrator using and type edits. Run GitNexus `impact` on `DelegationOrchestrator`, `AgentController.TryDecide`, and `PendingApprovalQueue` before the edit.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs. drg has named this PR.

### C7 — move `OverrideService` into `Delegation.Groups`

**NEEDS_OWNER.** drg names this PR before it starts. Relayed earlier on 2026-12-07: "Yes, make the C6/C7 DelegationOrchestrator steps NEEDS_OWNER."

`OverrideService` (`Orchestration/OverrideService.cs`) calls `HumanController`, `AgentController`, and `ICommandableTarget`. It does not name other Orchestration types. `DetachRejoinService` (`Groups/DetachRejoinService.cs:9–11`) is the only Groups → Orchestration signature. After the move that edge is intra-Groups. Confirm with the signature walk in the PR. If the move creates a new multi-node SCC, stop.

`DelegationOrchestrator` updates the field type (`_overrideService` at line 24, constructed into `_detachRejoinService` at line 49). `SimulationSession.cs` does not name `OverrideService`. `DelegationBridge.cs` is not edited. Bodies of `TakeDirectControl` and `ReleaseDirectControl` stay source-identical.

Cycle 4 breaks. SCC C has no multi-node component.

- Tests before: `OrchestratorOverrideTests`, `AgentAssignRebriefTests`, `OrchestratorOffGridTests`, `ControllerBadgeProjectionTests`. Bridge tests that call `DelegationBridge.TryTakeDirectControl` (`OffGridMvpEngagementDisabledTests`, `CoordinationBridgeTests`, `ObserverModeChromePresentationTests`) must stay green without a bridge diff.
- Risk: Low. Sensitivity: Medium (`TryTakeDirectControl` logs detach/rejoin). The move does not change those method bodies.

Verification gate: Gate R. Hash `17144800277401907079`. `ReplayGoldenSuiteTests` 6/6. `tests/regression/replay-golden-*` untouched. Empty session and bridge diffs. drg has named this PR.

## Step flags

| Step | NEEDS_OWNER | Edits |
|------|-------------|-------|
| S0 | No | New test file only |
| S1 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | `SimulationSession.cs`, new `IUnitPositionSource.cs` |
| S2 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.Watch.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S3 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.Logistics.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S4 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.CommsFeed.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S5 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.ReadModel.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S6 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.EngageLog.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S7 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.Damage.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S8 | **Yes.** drg approves the PR by number before any `SimulationSession` source lands | New `SimulationSession.Prime.cs` partial, plus `SimulationSession.cs` (member removal; the first partial adds `partial` to `public sealed class SimulationSession` at line 37) |
| S9 | — | No edit. Bound only |
| C1 | No, while session and bridge diffs are empty | `IHindsightOrderLogHook` namespace |
| C2 | No, while session and bridge diffs are empty | `CommsStateChangeRecord` namespace |
| C3 | No, while session and bridge diffs are empty | `AttentionCalculator.Evaluate` signature |
| C4 | No, while session and bridge diffs are empty | `CombatVfxProjection` static class |
| C5 | No, while session and bridge diffs are empty | `WeaponRecommendation` cluster |
| C6 | **Yes. drg names the PR first** | `Delegation.Approval` plus `DelegationOrchestrator` usings and types |
| C7 | **Yes. drg names the PR first** | `OverrideService` into `Groups` plus `DelegationOrchestrator` field type |

`DelegationBridge.Tick` and `CatalogWriteGate` are absent from this table on purpose.

## What this plan does not do

- No edit to `CatalogWriteGate`.
- No edit to `DelegationBridge.cs`, including `Tick`.
- No session file outside S1–S8.
- No `SimulationSession` source change until drg approves that step's PR by number.
- No C6 or C7 edit until drg names that step.
- No new assembly, no replay re-bless, no Data/Sim/UnityAdapter SCC work.
- No split of `DelegationOrchestrator`, `BalticReplayHarness`, or the files ranked 2–4 and 6–13 except the using and type-namespace updates named in C5–C7.
- No change to `tests/regression/replay-golden-*`.
