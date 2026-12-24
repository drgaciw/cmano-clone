# ADR-033: Large-file split and Delegation namespace cycles

## Status

**Proposed** — 2026-12-07. Analysis and plan only. This ADR proposes the S1–S8 partial-class split of `SimulationSession`. It does not authorize those source edits. It does not supersede the frozen-hub addendum [adr-simulation-session-frozen-hub-spirit1-2026-06-20.md](adr-simulation-session-frozen-hub-spirit1-2026-06-20.md). `DelegationBridge.Tick` and `CatalogWriteGate` writes stay out of this ADR's steps.

> **Amended 2026-12-24 (Stage 1B, docs-only).** Proposed single-batch owner approval for S1–S8, C6, and C7, behind a mechanical move-only check (ADR-037). Status stays **Proposed**. The batch text does not authorize source edits until drg accepts this ADR. **No relaxation of owner merge or CRITICAL gates takes effect until ADR-037's mechanical checks are live and required on GitHub.**

## Date

2026-12-07

## Last Verified

2026-12-07 against `main` `63fa9b10e32a022e3f92de62a6f43b065d55d687` (`feat(arch): split MissionEditor.Cli -> Ai.Host into IPC process (DRG-772) (#908)`).

Rebased from the 2026-11-20 draft that was written against `99a4d6e4be82dcf1bbce372caa47abef150f2b9b` (#879). That draft used a number that was already taken. This decision is ADR-033. See Numbering below.

Evidence:

- Physical line counts over `src/**/*.cs`, excluding `bin/`, `obj/`, and `*.Tests` projects. `SimulationSession.cs` is still 1,072 physical lines and 869 code lines, and `git diff 99a4d6e4..63fa9b10` for that file is empty. It is still one `sealed class`, not a partial.
- `namespace-scc-baseline.json` is unchanged since `46985f6c` (#877). It still pins the same three Delegation multi-node SCCs (16 namespaces). Signature files cited by the 2026-11-20 walk are byte-identical to `99a4d6e4` except `DelegationOrchestrator.cs`, which gained seven lines (`IsPlayerCommandTarget`, `SetPlayerCommandTargets`). That addition is another Orchestration → Targets signature. It is not a new back-edge.
- The last full PE metadata walk remains the 2026-11-20 walk: 856 intra-assembly signature edges, 156 of them inside the three Delegation cycles, matching the baseline SCC membership. This docs PR did not rebuild the Delegation DLL to recount those edges. Each implementation PR re-runs `NamespaceSccBaselineTests`.
- GitNexus impact was not run. This ADR edits no symbols.

## Decision Makers

Owner / Technical Director (drg). Drafted for DRG-775 / P2-13. Relayed by Projects Manager (not drg's own words in the drafting chat):

- 2026-12-07, 3:53 PM CT: "Have the P2-13 plan propose the SimulationSession partial-class split itself (S1–S8), each step still NEEDS_OWNER by PR."
- Earlier on 2026-12-07: "Yes, make the C6/C7 DelegationOrchestrator steps NEEDS_OWNER."

The 3:53 PM CT sentence is this ADR's original decision: ADR-033 proposes S1–S8. Historical rule: each of those steps was **NEEDS_OWNER** by PR number. **Amended 2026-12-24:** Stage 1B proposes one owner approval for the batch (S1–S8, C6, C7), each PR still required to pass the move-only check, characterization tests, unchanged replay hash, and no bridge diff. That batch rule is Proposed with this ADR and does not take effect until drg accepts it **and** ADR-037's checks are required.

## Summary

This ADR proposes the S1–S8 partial-class split of `SimulationSession` (1,072 physical lines). The split is partial classes of the same type, one file per step, before any new type. Leave `CatalogWriteGate` (2,667 lines) unsplit: it is extend-only, and it is not a step in this ADR.

Break the three Delegation namespace cycles by cutting the thin back-edges named below. Prefer moving a small type into a leaf namespace, or narrowing one method parameter, over rewriting `SimulationSession`, `DelegationOrchestrator`, or `DelegationBridge.Tick`. The heavy forward edges stay.

Sim outcomes, tick order (ADR-004), order-log row shape, and the Baltic production world hash `17144800277401907079` stay as they are. Items that would change those are listed in [p2-13-behavior-changes-for-feature.md](p2-13-behavior-changes-for-feature.md), not as steps. Step order, tests, and file:line citations are in [p2-13-large-file-split-and-delegation-namespace-cycles.md](p2-13-large-file-split-and-delegation-namespace-cycles.md).

## Numbering

| Number | File on `main` at `63fa9b10` | What it decides |
|--------|------------------------------|-----------------|
| ADR-031 | [adr-031-one-ci-system-github-actions-hosted.md](adr-031-one-ci-system-github-actions-hosted.md) | Unrelated. One CI system, **Proposed**, merged by PR #888 on 2026-11-20. This ADR does not depend on it. |
| ADR-032 | [adr-032-headless-nunit-5-unity-bundled-nunit.md](adr-032-headless-nunit-5-unity-bundled-nunit.md) | Headless tests on NUnit 5. **Accepted** 2026-11-20. Unrelated to the session split. |
| ADR-012 | [adr-012-defer-toe-orbat-builder-requirement.md](adr-012-defer-toe-orbat-builder-requirement.md) (relocated 2026-12-24; old `docs/adr/adr-0012-…` redirects) | Accepted 2026-06-20: defer formal requirements for a dedicated TO&E / ORBAT builder. Not reused. |
| ADR-033 | this file | Proposes the S1–S8 `SimulationSession` partial-class split, and the Delegation namespace-cycle cuts. **Proposed**. |

No partial-class split of `SimulationSession` is on `main`. This ADR is the proposal. A session file outside the set below is not a step.

## Engine Compatibility

| Field | Value |
|-------|-------|
| Engine | Unity 6.3 LTS client + .NET 11 headless (`global.json` SDK 11.0.100) |
| Domain | Core (C# assembly structure). No Unity API, scene, prefab, or UXML change |
| Knowledge Risk | LOW — no post-cutoff engine API |
| References Consulted | ADR-001, ADR-004, ADR-010, ADR-030, frozen-hub addendum, `NamespaceSccAnalyzer` |
| Post-Cutoff APIs Used | None |
| Verification Required | `ReplayGoldenSuiteTests` 6/6. Hash `17144800277401907079` unchanged. `tests/regression/replay-golden-*` untouched. `NamespaceSccBaselineTests` green. `DelegationBridge.cs` diff empty for every step. `SimulationSession.cs` diff empty on cycle steps |

## ADR Dependencies

| Relationship | ADR / artifact |
|--------------|----------------|
| **Depends on** | ADR-001 (namespace moves stay inside `ProjectAegis.Delegation`). ADR-004 (a partial move must not reorder `RunExecutingTick`). ADR-010 (presentation reads logs; it does not become sim authority). Frozen-hub addendum (hub edits stay gated) |
| **Enables** | Later, owner-named extractions only if drg names a type. Those extractions are not steps of this ADR. A smaller SCC pin once the baseline JSON is refreshed in the cycle PR that shrinks it |
| **Conflicts with** | None while Status is Proposed. ADR-031 is the unrelated one-CI proposal and is not a dependency. Accepting this ADR does not by itself waive the frozen hub |
| **Does not authorize** | `CatalogWriteGate` write-path edits. `DelegationBridge.Tick` or any `DelegationBridge.cs` edit. Replay golden re-bless. A new `ProjectAegis.*` assembly. A session file outside the partial set below |

## Context

### Problem

Two kinds of debt are large enough to plan, and small enough to pay down without changing behavior.

**File size.** On `63fa9b10` the largest non-test source files are still led by `CatalogWriteGate.cs` (2,667). `SqliteCatalogReader.cs` grew from 1,189 physical lines at `99a4d6e4` to 1,264 and is now third, ahead of `ScenarioDocumentEditor.cs` (1,263). `SimulationSession.cs` is still fifth at 1,072. This ADR proposes splitting it by the partial files in S1–S8. `CatalogWriteGate` is larger and is not split.

**Namespace cycles.** `NamespaceSccBaselineTests` (DRG-771 Lane C / CMA-30) pins intra-assembly strongly connected components from type signatures (base, interface, field, method, property). Method bodies do not create edges. The baseline still lists **3 multi-node SCCs covering 16 namespaces** in `ProjectAegis.Delegation`. The 2026-11-20 walk counted **13 elementary namespace cycles**, **26** namespace-to-namespace edges, and **156** signature edges inside those components. Membership has not changed. Data, Sim, and UnityAdapter cycles stay out of scope.

### Constraints

- Behavior-preserving. Same tick order, same log rows, same hash.
- `SimulationSession` edits, `DelegationOrchestrator` edits in steps C6 and C7, `DelegationBridge` hot path, and `CatalogWriteGate` writes are owner-only. This ADR reads the bridge and the write gate and does not schedule edits to either.
- Historical: **NEEDS_OWNER** on S1–S8 meant drg approved that step's PR by number; C6 and C7 meant drg named that PR before the edit. **Proposed 2026-12-24:** one batch approval covers S1–S8, C6, and C7 after ADR-037's move-only check is required. Until then the historical per-PR rule stays in force. C1–C5 and S0 are not **NEEDS_OWNER**.
- Cycle breaks must shrink SCCs. The gate fails if a new multi-node SCC appears. A subset of a baseline SCC passes.
- Namespace moves stay in the existing Delegation assembly (ADR-001, ADR-030). No new assembly.
- Public namespace changes are source-breaking for out-of-repo callers. They are allowed only for the types named in the decision, and only when in-repo call sites are updated in the same change.
- GitNexus impact is required before any later symbol edit. This draft supplies no impact number.

## Decision

### 1. This ADR proposes S1–S8: partial classes of the same type

ADR-033 proposes the split. Steps S1–S8 are that proposal. Each is its own pull request. **Proposed 2026-12-24:** one owner approval for the batch, provided each PR passes the ADR-037 move-only check, characterization tests, unchanged replay hash `17144800277401907079`, and an empty `DelegationBridge` diff. Until that batch rule is accepted and ADR-037 is required, no `SimulationSession` source change lands until drg approves that step's PR by number.

For `SimulationSession`, keep one `sealed class`. Move methods and their private fields into partial files along the responsibility groups in the plan. The executing tick stays a straight-line script in `SimulationSession.cs`:

1. `RecordObservedFireControl`
2. `Orchestrator.Tick` (approval auto-pause deferred until the tick returns)
3. `ReportCommsGridPositions`
4. Paused and not headless: `SurfaceRoePolicyDeniedEngagements`, then return
5. Keep `OrderKind.Engage` orders
6. Comms block appends `FireAbortReason.CommsDenied` and skips enqueue
7. `SwarmSalvoDeconfliction.Allocate`
8. `PrimeEngageWorld`, then `Sim.EnqueueEngagement`
9. `Sim.TickOnce`
10. `LogEngagementResults`
11. `SurfaceRoePolicyDeniedEngagements`
12. `ApplyCatalogDamageHotTick` (BDA lost targets call `ReportOwnSideLoss`)
13. Extra `TickOnce` calls when acceleration is greater than 1 and steps are not externally scheduled
14. `AdvanceLogisticsFsms`
15. Apply a deferred approval pause

`DelegationBridge.Tick` (`DelegationBridge.cs` lines 130–165) calls `Session.Tick` and then dispatches non-engage orders. No step edits that method or that file.

The only new session files this ADR allows are:

| File | Contents |
|------|----------|
| `IUnitPositionSource.cs` | The interface only. Same namespace. Still a `SimulationSession.cs` edit, so **NEEDS_OWNER** |
| `SimulationSession.cs` | Factories, held state, tick script. Not split further |
| `SimulationSession.Watch.cs` | Watch queue, pause gate, approval deferral, contact/loss reports |
| `SimulationSession.Logistics.cs` | Air and boat order application |
| `SimulationSession.CommsFeed.cs` | Position feed and `EvaluateOffGrid` |
| `SimulationSession.ReadModel.cs` | Fire-control, magazine, authority snapshot |
| `SimulationSession.EngageLog.cs` | Result logging, weapons-tight rows, ordnance bands |
| `SimulationSession.Damage.cs` | Catalog damage and BDA lifecycle |
| `SimulationSession.Prime.cs` | `PrimeEngageWorld` and `ResolveEngageVictim` |

A new collaborator type, an `IEngagementTickStep` list, a reorder of the script, or any other session file is outside this set. It is a hard no. It is not a step. It belongs in the Feature list if it would change behavior, or it waits until drg names a new type in a later ADR.

Other large files (`Program.cs`, `ScenarioDocumentEditor`, `SqliteCatalogReader`, importers, `BalticReplayHarness`, `SwarmController`, the large projection files) are ranked in the plan and are not split under this ADR. `Program.cs` and `ScenarioDocumentEditor` move to [ADR-035](adr-035-cli-command-registry-and-shared-file-splits.md) (Proposed). `DelegationOrchestrator` is not split. C6 and C7 may change its usings and field types only; they join the proposed batch approval under the same mechanical checks.

### 2. Break each Delegation cycle on its thin back-edge

Leave the natural forward edges (orchestrator → targets, decision log → comms state, read models → projection snapshots). Cut the back-edges below.

| SCC | Namespaces | Elementary cycles | Cut |
|-----|------------|-------------------|-----|
| A. Decision kernel | Attention, Comms, Decision, Hindsight, Sim, Trust | 4 | Move `IHindsightOrderLogHook` into `Delegation.Decision` (C1). Move `CommsStateChangeRecord` into `Delegation.Comms` (C2). Change `AttentionCalculator.Evaluate` so its signature takes contact count and active engagement count, same formula, instead of `ObservedState` (C3) |
| B. Read-model lattice | CombatEvents, Projection, SensorToShooter, TargetabilityAccept, ThreatAssessment | 4 | Move the static class `CombatVfxProjection` into `Delegation.CombatEvents` (C4). Leave `CombatVfxFrame`, `CombatVfxFireLine`, and `CombatVfxImpactMarker` in `Delegation.Projection`. Move `WeaponRecommendation` and the small types it names that do not reference Projection into a new leaf namespace `Delegation.WeaponAdvice` (C5) |
| C. Command kernel | Controllers, Groups, Orchestration, Targets, Watch | 5 | Move `AutonomyGate`, `GateResult`, `PendingApprovalQueue`, and `PendingApprovalEntry` into a new leaf namespace `Delegation.Approval` (C6, **NEEDS_OWNER**). Move `OverrideService` into `Delegation.Groups` (C7, **NEEDS_OWNER**) |

SCC C touches the hub on paper: the `Orchestration → Watch` signature edges are on `SimulationSession`. The opposite arc `Watch → Orchestration` is `WatchAutoPauseGate` naming `PendingApprovalQueue` / `PendingApprovalEntry`. Moving the queue type removes `Watch → Orchestration` and `Controllers → Orchestration` together. `SimulationSession` keeps its Watch properties. The session file is not edited. C6 and C7 still edit `DelegationOrchestrator`, so both are **NEEDS_OWNER** even when the session diff and the bridge diff are empty.

### 3. What "done" means for a cycle step

- The metadata SCC for `ProjectAegis.Delegation` is a subset of the baseline (the gate allows that).
- No new multi-node SCC.
- `SimulationSession.cs` and `DelegationBridge.cs` have an empty diff.
- `tests/regression/replay-golden-*` has an empty diff.
- `ReplayGoldenSuiteTests` is 6/6 and the Baltic production world hash is still `17144800277401907079`.
- In-repo callers compile. Public behavior of the moved types is unchanged.
- C6 and C7 have been named by drg, each in its own PR, before the edit starts.

Refreshing `namespace-scc-baseline.json` so it matches the smaller graph is bookkeeping in the same PR as the break. The gate allows a shrink without that refresh. Do the refresh anyway so the pin does not keep listing dead cycles.

## Alternatives considered (rejected)

| Option | Why rejected |
|--------|----------------|
| Number this decision ADR-031 | ADR-031 is the unrelated one-CI proposal (PR #888). This split is ADR-033's own decision |
| Land S1–S8 without drg approving each PR by number | The 2026-12-07 3:53 PM CT relay keeps every one of those steps **NEEDS_OWNER** |
| Extract `IEngagementTickStep` and run the session as a plugin list | A list can reorder or skip the pause early-return. That is a behavior change under ADR-004. Partials come first; a step list is not a step of this ADR |
| Split only files, leave the 3 SCCs | The SCC pin exists so cycles can shrink. File splits do not remove signature edges |
| Cut the heavy forward edges instead | Those edges are the larger side of each pair. The thin back-edge is the smaller, behavior-preserving cut |
| Move `SimulationSession` to another namespace to escape SCC C | Moving the session does not remove `WatchAutoPauseGate`'s edge to the queue type, and it edits the frozen hub |
| New assembly for read models or approval | ADR-001 and ADR-030 keep the copied Delegation DLL set stable. A namespace leaf inside the existing assembly is enough |
| Split `CatalogWriteGate` because it is the largest file | Extend-only. Not a step |
| Edit `DelegationBridge.Tick` to "make the cycle go away" | The command-kernel cycle is broken by C6 and C7, with an empty bridge diff. The hot path is not a step |
| Treat C6 or C7 as ordinary refactors because the session file is untouched | Relayed owner answer: both steps are **NEEDS_OWNER** because they edit `DelegationOrchestrator` |
| Treat method-body `using`s as cycles | The gate is signature metadata. Body uses are updated when a type moves. They are not SCC edges |

## Consequences

### Positive

- `SimulationSession` can be read by responsibility without a second type and without a new tick scheduler.
- The Delegation SCC count can go from 3 components / 16 namespaces to 0 multi-node components, which the existing gate already accepts as a shrink.
- The hub file stays out of the cycle-break diffs. The bridge hot path and the write gate stay out of every diff.

### Negative

- Several public types change namespace: `IHindsightOrderLogHook`, `CommsStateChangeRecord`, `CombatVfxProjection` (C4, `Projection` → `CombatEvents`), `WeaponRecommendation` (C5, `ThreatAssessment` → `WeaponAdvice`), `AutonomyGate`, `GateResult`, `PendingApprovalQueue`, `PendingApprovalEntry`, `OverrideService`, and the weapon-advice cluster. In-repo references move with them. Out-of-repo source that names the old namespace breaks.
- Partial files still compile as one type. GitNexus blast radius of `SimulationSession` does not shrink until a later, owner-named extraction. This ADR does not claim a blast-radius reduction. Partials do not lower impact ratings; ADR-034 (Proposed) is what would stop treating centrality as an automatic owner stop, and only after ADR-037 is required.
- `DelegationOrchestrator.cs` (654 physical lines on this SHA) is edited in C6 and C7. That edit is **NEEDS_OWNER**.

### Risks

| Risk | Mitigation |
|------|------------|
| A partial move accidentally edits a log or pause line | Engage logging, damage, and `PrimeEngageWorld` wait until characterization test S0 is green. Replay hash stays `17144800277401907079` |
| A session edit lands outside S1–S8, or lands before drg approves that step's PR by number | That edit is not authorized. Stop |
| Weapon-advice move drops a field `AllocationPlanProjection` reads | Move the whole record. Abort the move if any moved type's signature references `Delegation.Projection` |
| Approval leaf references `Orchestration` and opens a new SCC | Re-run the metadata walk in the C6 PR and stop if an edge points back |
| `CombatVfxFrame` moves with the static class | Leave the three records in `Projection`. Move only the static class |
| C6 or C7 starts before drg names the PR | The step is **NEEDS_OWNER**. Do not open the implementation PR |
| Stale GitNexus index | Do not start symbol edits until `impact` runs on the symbols the step touches |
| Baseline JSON left stale | Update it in the same PR as the break |

## Validation criteria

- `dotnet build ProjectAegis.sln` — 0 warnings.
- `dotnet test ProjectAegis.sln` — 0 failures, count at or above `production/test-floor.json`.
- `ReplayGoldenSuiteTests` — 6/6. Hash `17144800277401907079`. No diff under `tests/regression/replay-golden-*`.
- `NamespaceSccBaselineTests` green, with Delegation's multi-node SCC list equal to the post-step graph.
- For SCC A/B/C implementation PRs: empty diff for `SimulationSession.cs` and `DelegationBridge.cs`.
- For S1–S8: until the 2026-12-24 batch rule is accepted and ADR-037 is required, drg has approved that step's PR by number before any `SimulationSession` source change is in the pull request. After that, one batch approval plus the move-only check, characterization tests, unchanged hash, and empty bridge diff. The new file is one of the nine names above, and the tick script order is unchanged; before any change to `SimulationSession` or its public orchestration contract, the PR runs `gitnexus impact` (upstream) on `SimulationSession` and cites the result in the description (frozen-hub addendum).
- For C6 and C7: until the batch rule is accepted, drg has named that step. After that, they join the same batch under the same mechanical checks.

## GDD Requirements Addressed

No GDD rule changes. Determinism and tick order stay with ADR-004. Comms transition records stay the doc 19 / cyber-comms record shape; only their namespace is proposed to move. Weapon recommendations stay advisory.

## Performance Implications

- **CPU / memory / network:** none expected. Partials and namespace moves do not change allocations on the tick path if the move is textual.
- **Load time:** none. No new assembly.

## Migration Plan

See [p2-13-large-file-split-and-delegation-namespace-cycles.md](p2-13-large-file-split-and-delegation-namespace-cycles.md). Order:

1. Test-only characterization for the session tick's observable outputs (S0). No production edit.
2. Cycle breaks SCC A (C1–C3), then B (C4–C5), then C (C6–C7). Each is its own PR. C6 and C7 stay owner-gated until the Proposed batch rule is accepted. None edits the hub or the bridge.
3. Session partials S1–S8, proposed by this ADR, each its own PR. Until the batch rule is accepted and ADR-037 is required, no `SimulationSession` source change lands until drg approves that PR by number. S6–S8 wait until S0 is green.
4. Collaborator extraction is not a step.

## Related Decisions

- ADR-001, ADR-004, ADR-010, ADR-030
- ADR-031 is unrelated (one CI system, PR #888) and is not a dependency of this decision
- ADR-032 is unrelated (NUnit 5)
- `docs/architecture/adr-simulation-session-frozen-hub-spirit1-2026-06-20.md`
- Gate: `src/ProjectAegis.Data.Tests/Architecture/NamespaceSccBaselineTests.cs`, `NamespaceSccAnalyzer.cs`
- Baseline: `src/ProjectAegis.Data.Tests/Architecture/Baselines/namespace-scc-baseline.json`
- Linear: DRG-775. Notion: P2-13 `https://app.notion.com/p/41ef7cb4e4df81baa40beca1722a4fcf`
