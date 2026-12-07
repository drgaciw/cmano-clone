# Behavior changes — hand off to the Feature lane

Rebased onto `main` `63fa9b10e32a022e3f92de62a6f43b065d55d687`. The 2026-11-20 list was against `99a4d6e4be82dcf1bbce372caa47abef150f2b9b`. `SimulationSession.cs` is unchanged between those SHAs, so the session line numbers below still match.

These changes would alter sim output, replay bytes, or player-visible command results. They are not steps in [p2-13-large-file-split-and-delegation-namespace-cycles.md](p2-13-large-file-split-and-delegation-namespace-cycles.md). The refactor lane keeps today's formulas, row shapes, and tick order.

Anything outside the closed partial-class file set is also not a plan step, even when it would not change a hash. A new collaborator type waits for a later owner-named ADR. If that extraction changes a logged field or the tick order, it is Feature work and it is listed here.

Source-only namespace moves (`IHindsightOrderLogHook`, `CommsStateChangeRecord`, `CombatVfxProjection`, `WeaponRecommendation`, `AutonomyGate`, `GateResult`, `PendingApprovalQueue`, `PendingApprovalEntry`, `OverrideService`, the weapon-advice cluster) change the CLR namespace and break out-of-repo `using`s. They stay in the refactor lane when every field and verdict stays the same. C6 and C7 are still **NEEDS_OWNER** because they edit `DelegationOrchestrator`. That flag does not move them onto this list. They become Feature items only if a serializer or fingerprint starts depending on the old namespace, or if a method body changes.

## Tick and bridge

- Reorder, skip, or merge any step of `SimulationSession.RunExecutingTick` (`SimulationSession.cs` lines 293–397). The order is listed in ADR-033. ADR-004 is the constraint.
- Introduce an `IEngagementTickStep` list, a plugin pipeline, or a conditional that can skip `SurfaceRoePolicyDeniedEngagements` on the paused early return (lines 310–313).
- Change `Tick` vs `TickHeadless`: headless still advances while the clock is paused (`TickHeadless`, lines 282–290). Interactive `Tick` still returns early when paused.
- Change `DelegationBridge.Tick` (`DelegationBridge.cs` lines 130–165): when it calls `Session.Tick`, when it falls through to `Orchestrator.Tick`, or which orders it dispatches (non-engage only when a session exists). The method is not a refactor step.
- Change acceleration: extra `TickOnce` calls when `AccelerationFactor > 1` and `ExternallyScheduledSteps` is false (lines 386–390).

## Engagement, logs, replay

- Change `ResolveEngageVictim` defaults: red shooters resolve to `PrimaryBlueForceContactId` or `u1`; others resolve to `PreferredHostileByShooter`, then `PrimaryHostileContactId`, then `hostile-1` (lines 1048–1070).
- Change salvo deconfliction inputs or what happens to a pair `SwarmSalvoDeconfliction.Allocate` drops (lines 330–368). Dropped pairs are currently skipped with no denial row.
- Change the comms block: `CommsStateProjection.BlocksNewEngagement` appends `FireAbortReason.CommsDenied` and does not enqueue (lines 327–360).
- Change weapons-tight surfacing: a `PolicyDenialRecord` with `FireAbortReason.WeaponsTight` for this tick becomes an engagement row with `EngagementAbortReason.WeaponsTight` (lines 473–506). `BalticReplayHarnessPolicyEngageTests` locks this.
- Change engagement log shape: launched vs abort code, `SalvoSize`, `HasFireControlTrack`, magazine delta `-salvoSize`, outcome row, kill marking, or the no-result row when the result list is short (lines 582–666).
- Change ordnance bands or the shotgun threshold source (`MaybeEmitOrdnanceStateChange`, lines 1007–1043).
- Change catalog-damage application, withdraw-trial binding, or the BDA rule that marks lost targets and calls `ReportOwnSideLoss` only for the sorted lost set (lines 509–579).
- Any Baltic production world hash other than `17144800277401907079`, including a re-bless. That is an owner ADR, not a refactor. `tests/regression/replay-golden-*` stays untouched by every refactor step.

## Attention, approval, override, advice

- Change the attention load formula or the 1.0 / 1.25 / 1.5 budget multiples (`AttentionCalculator.cs` lines 12–20). Passing the same two fields through a narrower signature is the refactor (C3). Changing a coefficient is Feature.
- Change `AutonomyGate` verdicts (`AutonomyGate.cs` lines 19–37): Manual, Assisted-low, Assisted, Semi/Full, or the ROE reject path. Moving the type (C6) is the refactor and is **NEEDS_OWNER**. Changing a verdict is Feature.
- Change `PendingApprovalQueue` idempotency (duplicate `OrderId` ignored) or the approve/reject/drain contract.
- Change `OverrideService.TakeDirectControl` / `ReleaseDirectControl` (`OverrideService.cs` lines 8–27): suspend-and-replace vs resume-suspended vs clear. Moving the type (C7) is the refactor and is **NEEDS_OWNER**. Changing a body is Feature.
- Drop or reinterpret `WeaponRecommendation` fields while moving `AllocationPlanAllocation.Recommendation`. The refactor (C5) moves the whole record. A narrower advice DTO is Feature.
- Change combat VFX hold times (`FireLineHoldSeconds` 4.0, `ImpactHoldSeconds` 6.0) or which phases draw markers. Moving the static class (C4) is the refactor. Changing a hold is Feature.
- Make `DecisionLog.HindsightHook` affect append order, fingerprints, or which rows are written. The property comment at `DecisionLog.cs` line 10 says the hook does not affect append semantics or fingerprints. Changing that is Feature.

## Pause and watch

- Auto-pause on a different watch class, or resume while a pause-class card is still unacknowledged (`TryResumeSim`, lines 159–168). `ResumeSim` currently bypasses the gate for legacy callers (`SimulationSessionWatchAttentionTests.ResumeSim_bypasses_gate_for_legacy_callers`). Closing that bypass is Feature.
- Apply the approval auto-pause inside `Orchestrator.Tick` instead of after it when `ExternallyScheduledSteps` is set (lines 179–197 and 392–396). The deferral is intentional.

## Owned surfaces that are not refactor steps

- Splitting or rewriting `CatalogWriteGate` write paths. Extend-only. A behavior change there is a catalog-write feature with human approve.
- Editing `DelegationBridge.Tick` to remove a cycle. The command-kernel cycle is broken by C6 and C7, with an empty bridge diff.
- Moving `ObservedState` or `PlatformDamageChangeRecord` so Attention or Sim stops naming them. Both types are named from `SimulationSession` (`Tick` at line 265, damage changes at line 551). A namespace move of either type is outside the closed partial set. It is Feature if any logged field changes with it.
- A session partial whose file name is not in the closed set in the plan (`IUnitPositionSource.cs` and the eight `SimulationSession*.cs` names). That edit is not a step.
