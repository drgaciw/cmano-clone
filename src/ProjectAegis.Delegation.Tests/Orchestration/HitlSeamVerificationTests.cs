namespace ProjectAegis.Delegation.Tests.Orchestration;

using System.Reflection;
using ProjectAegis.Delegation.Controllers;
using ProjectAegis.Delegation.Core;
using ProjectAegis.Delegation.Decision;
using ProjectAegis.Delegation.Orchestration;
using ProjectAegis.Delegation.Sim;
using ProjectAegis.Delegation.Targets;
using ProjectAegis.Delegation.Traits;
using ProjectAegis.Sim.Policy;
using NUnit.Framework;

/// <summary>
/// DRG-247 / AGD-06 / HOL-10: headless verification of existing HITL seams.
/// Exercises orchestrator command APIs only — no Tick hotpath edits, no production changes.
/// </summary>
[TestFixture]
public sealed class HitlSeamVerificationTests
{
    [Test]
    public void TryTakeDirectControl_suspends_same_agent_instance_and_activates_human()
    {
        var (orchestrator, unit, agent) = AssignedStandaloneUnit();

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(unit.Slot.SuspendedAgent, Is.SameAs(agent));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(1));
        Assert.That(orchestrator.DecisionLog.ControllerChanges[0].NewKind, Is.EqualTo("Human"));
    }

    [Test]
    public void TryReleaseDirectControl_resumes_same_agent_instance()
    {
        var (orchestrator, unit, agent) = AssignedStandaloneUnit();
        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(2));
        Assert.That(orchestrator.DecisionLog.ControllerChanges[1].PreviousKind, Is.EqualTo("Human"));
    }

    [Test]
    public void TryReleaseDirectControl_retains_agent_task_policy_rng_and_next_decision_schedule()
    {
        var (orchestrator, unit, agent) = AssignedStandaloneUnit(globalSeed: 11);
        orchestrator.BeginExecution();
        orchestrator.Tick(State(0, unit.Id));

        var traitsBefore = agent.Traits;
        var experienceBefore = agent.Experience;
        var policySnapshotBefore = agent.PolicySnapshotId;
        var effectivePolicyBefore = agent.EffectivePolicy;
        var autonomyBefore = agent.Autonomy;
        var attentionBefore = agent.AttentionBudget;
        var rngStateBefore = ReadRngState(agent.Rng);
        var nextDecisionBefore = ReadNextDecisionSimTime(agent);
        var decisionsBefore = CountKind(orchestrator, OrderLogEntryKind.AgentDecision);

        Assert.That(decisionsBefore, Is.GreaterThan(0), "Pre-condition: agent must have decided once.");
        Assert.That(nextDecisionBefore, Is.GreaterThan(0));

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 1.05), Is.True);

        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(agent.Traits, Is.EqualTo(traitsBefore));
        Assert.That(agent.Experience, Is.SameAs(experienceBefore));
        Assert.That(agent.PolicySnapshotId, Is.EqualTo(policySnapshotBefore));
        Assert.That(agent.EffectivePolicy, Is.EqualTo(effectivePolicyBefore));
        Assert.That(agent.Autonomy, Is.EqualTo(autonomyBefore));
        Assert.That(agent.AttentionBudget, Is.EqualTo(attentionBefore));
        Assert.That(ReadRngState(agent.Rng), Is.EqualTo(rngStateBefore));
        Assert.That(ReadNextDecisionSimTime(agent), Is.EqualTo(nextDecisionBefore));

        orchestrator.Tick(State(nextDecisionBefore - 0.01, unit.Id));
        Assert.That(
            CountKind(orchestrator, OrderLogEntryKind.AgentDecision),
            Is.EqualTo(decisionsBefore),
            "Held schedule must still suppress a decision before the retained next-decision time.");

        orchestrator.Tick(State(nextDecisionBefore, unit.Id));
        Assert.That(
            CountKind(orchestrator, OrderLogEntryKind.AgentDecision),
            Is.EqualTo(decisionsBefore + 1),
            "After release the same agent must continue its next scheduled decision.");
        Assert.That(ReadRngState(agent.Rng), Is.Not.EqualTo(rngStateBefore));
    }

    [Test]
    public void Repeated_take_and_release_does_not_duplicate_controllers_or_log_events()
    {
        var (orchestrator, unit, agent) = AssignedStandaloneUnit();

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        var human = unit.Slot.Active;
        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1.1), Is.True);
        Assert.That(unit.Slot.Active, Is.SameAs(human), "Redundant take must keep the same HumanController.");
        Assert.That(unit.Slot.SuspendedAgent, Is.SameAs(agent));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(1));

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2.1), Is.False);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(2));

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 3), Is.True);
        Assert.That(unit.Slot.SuspendedAgent, Is.SameAs(agent));
        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 4), Is.True);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(4));
        Assert.That(
            orchestrator.DecisionLog.ChronologicalEntries().Count(e => e.Kind == OrderLogEntryKind.ControllerChange),
            Is.EqualTo(4));
    }

    [Test]
    public void TryTakeDirectControl_group_member_detaches_sets_replan_and_logs_events()
    {
        var (orchestrator, group, unit, groupAgent) = GroupWithMember();

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 5), Is.True);
        Assert.That(unit.IsDetachedFromGroup, Is.True);
        Assert.That(unit.DetachedFromGroupId, Is.EqualTo(group.Id));
        Assert.That(group.Members, Does.Not.Contain(unit.Id));
        Assert.That(group.PendingReplan, Is.True);
        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(group.Slot.Active, Is.SameAs(groupAgent));

        var entries = orchestrator.DecisionLog.ChronologicalEntries();
        Assert.That(entries.Count(e => e.Kind == OrderLogEntryKind.GroupMemberDetach), Is.EqualTo(1));
        Assert.That(entries.Count(e => e.Kind == OrderLogEntryKind.ControllerChange), Is.EqualTo(1));
    }

    [Test]
    public void TryReleaseDirectControl_rejoins_member_under_group_agent_with_no_unit_controller()
    {
        var (orchestrator, group, unit, groupAgent) = GroupWithMember();
        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        group.ClearReplanPending();

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(unit.IsDetachedFromGroup, Is.False);
        Assert.That(group.Members, Does.Contain(unit.Id));
        Assert.That(unit.Slot.Active, Is.Null, "Rejoined member must not keep its own controller.");
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
        Assert.That(group.Slot.Active, Is.SameAs(groupAgent));
        Assert.That(
            orchestrator.DecisionLog.ChronologicalEntries().Count(e => e.Kind == OrderLogEntryKind.GroupMemberRejoin),
            Is.EqualTo(1));
    }

    [Test]
    public void Repeated_group_take_and_release_does_not_duplicate_detach_or_rejoin_events()
    {
        var (orchestrator, group, unit, _) = GroupWithMember();

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.True);
        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1.1), Is.True);
        Assert.That(
            orchestrator.DecisionLog.ChronologicalEntries().Count(e => e.Kind == OrderLogEntryKind.GroupMemberDetach),
            Is.EqualTo(1));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Has.Count.EqualTo(1));

        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.True);
        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2.1), Is.False);
        Assert.That(
            orchestrator.DecisionLog.ChronologicalEntries().Count(e => e.Kind == OrderLogEntryKind.GroupMemberRejoin),
            Is.EqualTo(1));
        Assert.That(group.Members, Does.Contain(unit.Id));
    }

    [Test]
    public void AttachReplayViewer_refuses_orchestrator_take_and_release_without_slot_or_log_change()
    {
        var (orchestrator, unit, agent) = AssignedStandaloneUnit();
        orchestrator.AttachReplayViewer = true;
        var logCount = orchestrator.DecisionLog.ChronologicalEntries().Count;
        var fingerprint = orchestrator.DecisionLog.ComputeFingerprint();

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 1), Is.False);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);

        unit.Slot.SetActive(new HumanController());
        Assert.That(orchestrator.TryReleaseDirectControl(unit, simTime: 2), Is.False);
        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());

        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Has.Count.EqualTo(logCount));
        Assert.That(orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprint));
        Assert.That(orchestrator.DecisionLog.ControllerChanges, Is.Empty);
    }

    [Test]
    public void AttachReplayViewer_refuses_group_member_take_without_detach_or_log()
    {
        var (orchestrator, group, unit, _) = GroupWithMember();
        orchestrator.AttachReplayViewer = true;

        Assert.That(orchestrator.TryTakeDirectControl(unit, simTime: 5), Is.False);
        Assert.That(unit.IsDetachedFromGroup, Is.False);
        Assert.That(group.Members, Does.Contain(unit.Id));
        Assert.That(group.PendingReplan, Is.False);
        Assert.That(unit.Slot.Active, Is.Null);
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Is.Empty);
    }

    [Test]
    public void TryRejectPendingOrder_removes_proposal_and_leaves_decision_log_unchanged()
    {
        var orchestrator = ManualApprovalOrchestrator(out var unit);
        QueueOnePending(orchestrator, unit);

        var pendingId = orchestrator.PendingApprovals[0].Order.Id;
        var countBefore = orchestrator.DecisionLog.ChronologicalEntries().Count;
        var fingerprintBefore = orchestrator.DecisionLog.ComputeFingerprint();
        var snapshotBefore = orchestrator.DecisionLog.ChronologicalEntries().ToArray();

        Assert.That(orchestrator.TryRejectPendingOrder(pendingId), Is.True);
        Assert.That(orchestrator.PendingApprovals.Any(e => e.Order.Id == pendingId), Is.False);
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Has.Count.EqualTo(countBefore));
        Assert.That(orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprintBefore));
        Assert.That(orchestrator.DecisionLog.ChronologicalEntries(), Is.EqualTo(snapshotBefore));
    }

    private static (DelegationOrchestrator Orchestrator, UnitTarget Unit, AgentController Agent)
        AssignedStandaloneUnit(int globalSeed = 1)
    {
        var orchestrator = new DelegationOrchestrator(globalSeed);
        var unit = new UnitTarget(new TargetId("u1"));
        var agent = orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        orchestrator.AssignAgentToTarget(agent, unit, EffectivePolicy.DefaultFree);
        orchestrator.Register(unit);
        return (orchestrator, unit, agent);
    }

    private static (DelegationOrchestrator Orchestrator, GroupTarget Group, UnitTarget Unit, AgentController GroupAgent)
        GroupWithMember()
    {
        var orchestrator = new DelegationOrchestrator(1);
        var group = new GroupTarget(new TargetId("g1"));
        var unit = new UnitTarget(new TargetId("u1"));
        group.AddMember(unit.Id);
        orchestrator.Register(group);
        orchestrator.Register(unit);

        var groupAgent = orchestrator.CreateAgent(
            new AgentId("ga"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        group.Slot.SetActive(groupAgent);
        return (orchestrator, group, unit, groupAgent);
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
            orchestrator.Tick(State(i, unit.Id));
            if (orchestrator.PendingApprovals.Count > 0)
            {
                return;
            }
        }

        Assert.Fail("Pre-condition: Manual autonomy must queue at least one pending proposal.");
    }

    private static ObservedState State(double simTime, TargetId unitId) =>
        new(simTime, ContactCount: 2, ActiveEngagementCount: 0,
            new Dictionary<TargetId, bool> { [unitId] = true });

    private static int CountKind(DelegationOrchestrator orchestrator, OrderLogEntryKind kind) =>
        orchestrator.DecisionLog.ChronologicalEntries().Count(e => e.Kind == kind);

    private static ulong ReadRngState(SeededRng rng) =>
        (ulong)typeof(SeededRng)
            .GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(rng)!;

    private static double ReadNextDecisionSimTime(AgentController agent) =>
        (double)typeof(AgentController)
            .GetField("_nextDecisionSimTime", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(agent)!;
}
