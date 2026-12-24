namespace ProjectAegis.Delegation.Tests.Orchestration;

using System.Reflection;
using ProjectAegis.Delegation.Controllers;
using ProjectAegis.Delegation.Core;
using ProjectAegis.Delegation.Decision;
using ProjectAegis.Delegation.Orchestration;
using ProjectAegis.Delegation.Sim;
using ProjectAegis.Delegation.Targets;
using ProjectAegis.Delegation.Traits;
using Policy;
using ProjectAegis.Sim.Policy;
using NUnit.Framework;

/// <summary>
/// DRG-247 KNOWN GAP characterization. These tests pin current (buggy) behavior so the
/// suite stays green today and fails when a follow-up fix lands. Do not "fix" production
/// from this fixture. G1 and G3a fixes are separate follow-up PRs per Decision.
/// G2 closed in DRG-349 (H6 save/resume): pause/resume agent commands now exist.
/// </summary>
[TestFixture]
public sealed class HitlSeamKnownGapCharacterizationTests
{
    /// <summary>
    /// KNOWN GAP G1: Unity host <c>DelegationBridgeHost.EnsureHumanControl</c>
    /// (unity/ProjectAegis/Assets/Scripts/Runtime/DelegationBridgeHost.cs:1188-1201,
    /// line 1200: <c>binding.Target.Slot.SetActive(new HumanController())</c>)
    /// installs a HumanController by direct slot write. Headless reproduction of that
    /// equivalent call: no suspension, agent lost, later release clears the slot.
    /// </summary>
    [Test]
    public void KnownGap_G1_direct_Slot_SetActive_HumanController_drops_agent_without_suspension()
    {
        var orchestrator = new DelegationOrchestrator(1);
        var unit = new UnitTarget(new TargetId("u1"));
        var agent = orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        orchestrator.AssignAgentToTarget(agent, unit, EffectivePolicy.DefaultFree);
        orchestrator.Register(unit);
        var logCountBefore = orchestrator.DecisionLog.ChronologicalEntries().Count;
        var fingerprintBefore = orchestrator.DecisionLog.ComputeFingerprint();

        unit.Slot.SetActive(new HumanController());

        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(unit.Slot.SuspendedAgent, Is.Null, "G1: direct SetActive does not suspend the agent.");
        Assert.That(unit.Slot.Active, Is.Not.SameAs(agent));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Is.Empty);
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Has.Count.EqualTo(logCountBefore),
            "G1: direct SetActive does not append ControllerChange or any other log entry.");
        Assert.That(orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprintBefore));

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(unit.Slot.Active, Is.Null, "G1: release after direct slot write leaves no controller.");
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
    }

    /// <summary>
    /// KNOWN GAP G1 (group member): the same direct slot write does not detach, does not
    /// set PendingReplan, and does not log GroupMemberDetach / ControllerChange.
    /// </summary>
    [Test]
    public void KnownGap_G1_direct_Slot_SetActive_on_group_member_skips_detach_and_logs()
    {
        var orchestrator = new DelegationOrchestrator(1);
        var group = new GroupTarget(new TargetId("g1"));
        var unit = new UnitTarget(new TargetId("u1"));
        group.AddMember(unit.Id);
        orchestrator.Register(group);
        orchestrator.Register(unit);
        group.Slot.SetActive(new AgentController(
            new AgentId("ga"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous,
            new SeededRng(1, 2),
            new StubPatrolPolicy(),
            attentionBudget: 20));

        unit.Slot.SetActive(new HumanController());

        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(unit.IsDetachedFromGroup, Is.False, "G1: direct SetActive does not detach.");
        Assert.That(group.Members, Does.Contain(unit.Id));
        Assert.That(group.PendingReplan, Is.False);
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Is.Empty);

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(unit.Slot.Active, Is.Null);
        Assert.That(group.Members, Does.Contain(unit.Id));
    }

    /// <summary>
    /// KNOWN GAP G1: direct slot write ignores AttachReplayViewer. The orchestrator
    /// take/release path refuses; this host-equivalent write still mutates the slot.
    /// </summary>
    [Test]
    public void KnownGap_G1_direct_Slot_SetActive_bypasses_AttachReplayViewer()
    {
        var orchestrator = new DelegationOrchestrator(1) { AttachReplayViewer = true };
        var unit = new UnitTarget(new TargetId("u1"));
        var agent = orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        unit.Slot.SetActive(agent);
        orchestrator.Register(unit);

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.False);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));

        unit.Slot.SetActive(new HumanController());

        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>(),
            "G1: host-equivalent SetActive still writes the slot while the viewer is attached.");
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Is.Empty);
    }

    /// <summary>
    /// KNOWN GAP G1 source pin: DelegationBridgeHost.EnsureHumanControl still writes
    /// HumanController directly onto the slot (line 1200). Optional path walk from the
    /// test BaseDirectory up to ProjectAegis.sln.
    /// </summary>
    [Test]
    public void KnownGap_G1_DelegationBridgeHost_source_still_contains_direct_slot_write()
    {
        var repoRoot = FindRepoRoot();
        Assert.That(repoRoot, Is.Not.Null, "Repo root with ProjectAegis.sln must be resolvable from the test run.");

        var hostPath = Path.Combine(
            repoRoot!,
            "unity",
            "ProjectAegis",
            "Assets",
            "Scripts",
            "Runtime",
            "DelegationBridgeHost.cs");
        Assert.That(File.Exists(hostPath), Is.True, hostPath);

        var source = File.ReadAllText(hostPath);
        Assert.That(source, Does.Contain("private void EnsureHumanControl(EntityKey entityKey)"));
        Assert.That(
            source,
            Does.Contain("binding.Target.Slot.SetActive(new ProjectAegis.Delegation.Controllers.HumanController());"),
            "G1 pin: EnsureHumanControl still installs HumanController by direct slot write (DelegationBridgeHost.cs:1200).");
    }

    /// <summary>
    /// KNOWN GAP G3a: <see cref="DelegationOrchestrator.TryRejectPendingOrder"/>
    /// (DelegationOrchestrator.cs:223-224) has no AttachReplayViewer check. Under the
    /// viewer a reject still removes the proposal from the queue.
    /// </summary>
    [Test]
    public void KnownGap_G3a_TryRejectPendingOrder_under_AttachReplayViewer_still_removes_proposal()
    {
        var orchestrator = ManualApprovalOrchestrator(out var unit);
        QueueOnePending(orchestrator, unit);
        var pendingId = orchestrator.PendingApprovals[0].Order.Id;
        var fingerprintBefore = orchestrator.DecisionLog.ComputeFingerprint();

        orchestrator.AttachReplayViewer = true;

        Assert.That(orchestrator.TryRejectPendingOrder(pendingId), Is.True,
            "G3a: reject is not refused while AttachReplayViewer is attached.");
        Assert.That(orchestrator.PendingApprovals.Any(e => e.Order.Id == pendingId), Is.False);
        Assert.That(orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprintBefore),
            "Reject still does not mutate the order log; the gap is the missing viewer guard.");
    }

    /// <summary>
    /// KNOWN GAP G3a: <see cref="DelegationOrchestrator.TryApprovePendingOrder"/>
    /// (DelegationOrchestrator.cs:216-217) likewise has no AttachReplayViewer check.
    /// </summary>
    [Test]
    public void KnownGap_G3a_TryApprovePendingOrder_under_AttachReplayViewer_still_promotes_proposal()
    {
        var orchestrator = ManualApprovalOrchestrator(out var unit);
        QueueOnePending(orchestrator, unit);
        var pendingId = orchestrator.PendingApprovals[0].Order.Id;

        orchestrator.AttachReplayViewer = true;

        Assert.That(orchestrator.TryApprovePendingOrder(pendingId), Is.True,
            "G3a: approve is not refused while AttachReplayViewer is attached.");
        Assert.That(orchestrator.PendingApprovals.Any(e => e.Order.Id == pendingId), Is.False);
    }

    /// <summary>
    /// KNOWN GAP G3c: replay refusal is a bare <c>false</c> with no "disabled, viewer attached"
    /// reason on the orchestrator/bridge APIs. Unity host
    /// <c>TryTakeControlOfSelected</c> / <c>TryReturnToAgentOfSelected</c>
    /// (DelegationBridgeHost.cs:949-951, 988-991) map that false to
    /// TAKE_CONTROL_FAILED / RETURN_TO_AGENT_FAILED.
    /// </summary>
    [Test]
    public void KnownGap_G3c_replay_refusal_returns_false_without_disabled_viewer_reason()
    {
        var take = typeof(DelegationOrchestrator).GetMethod(nameof(DelegationOrchestrator.TryTakeDirectControl));
        var release = typeof(DelegationOrchestrator).GetMethod(nameof(DelegationOrchestrator.TryReleaseDirectControl));
        Assert.That(take, Is.Not.Null);
        Assert.That(release, Is.Not.Null);
        Assert.That(take!.ReturnType, Is.EqualTo(typeof(bool)));
        Assert.That(release!.ReturnType, Is.EqualTo(typeof(bool)));
        Assert.That(take.GetParameters().Any(p => p.IsOut || p.ParameterType == typeof(string).MakeByRefType()), Is.False,
            "G3c: TryTakeDirectControl reports no disabled/viewer-attached reason.");
        Assert.That(release.GetParameters().Any(p => p.IsOut || p.ParameterType == typeof(string).MakeByRefType()), Is.False,
            "G3c: TryReleaseDirectControl reports no disabled/viewer-attached reason.");

        var repoRoot = FindRepoRoot();
        Assert.That(repoRoot, Is.Not.Null);
        var hostPath = Path.Combine(
            repoRoot!,
            "unity",
            "ProjectAegis",
            "Assets",
            "Scripts",
            "Runtime",
            "DelegationBridgeHost.cs");
        var source = File.ReadAllText(hostPath);
        Assert.That(source, Does.Contain("reason = \"TAKE_CONTROL_FAILED\";"));
        Assert.That(source, Does.Contain("reason = \"RETURN_TO_AGENT_FAILED\";"));
        Assert.That(source, Does.Not.Contain("disabled, viewer attached"));
    }

    /// <summary>
    /// KNOWN GAP G4: <see cref="DelegationOrchestrator.TryReleaseDirectControl"/>
    /// (DelegationOrchestrator.cs:372-399) ignores pending human orders. Release succeeds
    /// and discards the HumanController queue with the controller instance.
    /// </summary>
    [Test]
    public void KnownGap_G4_TryReleaseDirectControl_succeeds_while_human_orders_are_pending()
    {
        var orchestrator = new DelegationOrchestrator(1);
        var unit = new UnitTarget(new TargetId("u1"));
        var agent = orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        orchestrator.AssignAgentToTarget(agent, unit, EffectivePolicy.DefaultFree);
        orchestrator.Register(unit);

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        var human = (HumanController)unit.Slot.Active!;
        human.Enqueue(new Order(new OrderId(1), unit.Id, 1, OrderKind.Hold, RiskLevel.Low), executeSimTick: 10);
        Assert.That(human.PendingOrderCount, Is.EqualTo(1));

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True,
            "G4: release ignores pending human orders.");
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(unit.Slot.Active, Is.Not.InstanceOf<HumanController>());
    }

    /// <summary>
    /// KNOWN GAP G5: group <c>PendingReplan</c> is set on detach (and rejoin) but
    /// <see cref="DelegationOrchestrator.Tick"/> only clears the flag
    /// (DelegationOrchestrator.cs:497-500) and never consumes it for a replan.
    /// </summary>
    [Test]
    public void KnownGap_G5_PendingReplan_is_cleared_on_Tick_without_a_replan_effect()
    {
        var orchestrator = new DelegationOrchestrator(1);
        var group = new GroupTarget(new TargetId("g1"));
        var unit = new UnitTarget(new TargetId("u1"));
        group.AddMember(unit.Id);
        orchestrator.Register(group);
        orchestrator.Register(unit);
        group.Slot.SetActive(orchestrator.CreateAgent(
            new AgentId("ga"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous));

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        Assert.That(group.PendingReplan, Is.True);

        orchestrator.BeginExecution();
        var logBeforeTick = orchestrator.DecisionLog.ChronologicalEntries().Count;
        orchestrator.Tick(new ObservedState(
            1,
            ContactCount: 2,
            ActiveEngagementCount: 0,
            new Dictionary<TargetId, bool> { [unit.Id] = true, [group.Id] = true }));

        Assert.That(group.PendingReplan, Is.False,
            "G5: Tick clears PendingReplan; the flag is not consumed as a replan command.");
        Assert.That(
            orchestrator.DecisionLog.ChronologicalEntries().Skip(logBeforeTick)
                .Any(e => e.Kind is OrderLogEntryKind.GroupMemberDetach or OrderLogEntryKind.GroupMemberRejoin),
            Is.False,
            "G5: clearing PendingReplan emits no detach/rejoin/replan log.");
    }

    /// <summary>
    /// CLOSED GAP G2: H6 save/resume (DRG-349) ships pause/resume agent commands on
    /// <see cref="DelegationOrchestrator"/>. Take/release remain the handoff APIs;
    /// pause/resume suspend and restore autonomous decisions without swapping the controller.
    /// </summary>
    [Test]
    public void ClosedGap_G2_orchestrator_exposes_pause_and_resume_agent_commands()
    {
        var names = typeof(DelegationOrchestrator)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Select(m => m.Name)
            .ToArray();

        Assert.That(names, Does.Contain(nameof(DelegationOrchestrator.TryTakeDirectControl)));
        Assert.That(names, Does.Contain(nameof(DelegationOrchestrator.TryReleaseDirectControl)));
        Assert.That(names, Does.Contain(nameof(DelegationOrchestrator.TryPauseAgentActions)));
        Assert.That(names, Does.Contain(nameof(DelegationOrchestrator.TryResumeAgentActions)));
    }

    private static DelegationOrchestrator ManualApprovalOrchestrator(out UnitTarget unit)
    {
        var orchestrator = new DelegationOrchestrator(
            globalSeed: 7,
            policyEvaluator: new PolicyEvaluator(_ => EffectivePolicy.DefaultFree));
        unit = new UnitTarget(new TargetId("u1"));
        var agent = orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.Manual);
        unit.Slot.SetActive(agent);
        orchestrator.Register(unit);
        orchestrator.BeginExecution();
        return orchestrator;
    }

    private static void QueueOnePending(DelegationOrchestrator orchestrator, UnitTarget unit)
    {
        for (var i = 0; i < 15; i++)
        {
            orchestrator.Tick(new ObservedState(
                i,
                ContactCount: 2,
                ActiveEngagementCount: 0,
                new Dictionary<TargetId, bool> { [unit.Id] = true }));
            if (orchestrator.PendingApprovals.Count > 0)
            {
                return;
            }
        }

        Assert.Fail("Pre-condition: Manual autonomy must queue at least one pending proposal.");
    }

    private static string? FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 10; i++)
        {
            if (File.Exists(Path.Combine(dir, "ProjectAegis.sln")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName ?? dir;
        }

        return null;
    }
}
