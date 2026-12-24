namespace ProjectAegis.Delegation.UnityAdapter.Tests.Bridge;

using Controllers;
using Core;
using Decision;
using Orchestration;
using Targets;
using Traits;
using ProjectAegis.Delegation.UnityAdapter.Bridge;
using ProjectAegis.Sim.Policy;
using NUnit.Framework;

/// <summary>
/// DRG-247 Seam 3 / HOL-10: DelegationBridge and C2PlayerCommandBridge refuse HITL
/// mutations while AttachReplayViewer is attached. Also pins that hold/rtb/abort
/// commands require human control.
/// </summary>
[TestFixture]
public sealed class HitlSeamBridgeReplayGuardTests
{
    [Test]
    public void Bridge_TryTakeDirectControl_under_viewer_leaves_slot_and_log_unchanged()
    {
        var bridge = BridgeWithAssignedAgent(out var unit, out var agent);
        var fingerprint = bridge.Orchestrator.DecisionLog.ComputeFingerprint();
        var logCount = bridge.Orchestrator.DecisionLog.ChronologicalEntries().Count;
        bridge.AttachReplayViewer = true;

        Assert.That(bridge.TryTakeDirectControl(new EntityKey(1), simTime: 1), Is.False);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
        Assert.That(bridge.Orchestrator.DecisionLog.ChronologicalEntries(), Has.Count.EqualTo(logCount));
        Assert.That(bridge.Orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprint));
        Assert.That(bridge.Orchestrator.DecisionLog.ControllerChanges, Is.Empty);
    }

    [Test]
    public void Bridge_TryReleaseDirectControl_under_viewer_leaves_human_slot_and_log_unchanged()
    {
        var bridge = BridgeWithAssignedAgent(out var unit, out var agent);
        Assert.That(bridge.TryTakeDirectControl(new EntityKey(1), simTime: 1), Is.True);
        var fingerprint = bridge.Orchestrator.DecisionLog.ComputeFingerprint();
        var logCount = bridge.Orchestrator.DecisionLog.ChronologicalEntries().Count;
        bridge.AttachReplayViewer = true;

        Assert.That(bridge.TryReleaseDirectControl(new EntityKey(1), simTime: 2), Is.False);
        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(unit.Slot.SuspendedAgent, Is.SameAs(agent));
        Assert.That(bridge.Orchestrator.DecisionLog.ChronologicalEntries(), Has.Count.EqualTo(logCount));
        Assert.That(bridge.Orchestrator.DecisionLog.ComputeFingerprint(), Is.EqualTo(fingerprint));
    }

    [Test]
    public void Bridge_TryEnqueueHumanOrder_is_refused_under_replay_viewer()
    {
        var bridge = new DelegationBridge(1, mvpEngagement: false);
        var unit = bridge.Registry.RegisterUnit(new EntityKey(10), "u10");
        unit.Target.Slot.SetActive(new HumanController());
        bridge.AttachReplayViewer = true;

        Assert.That(bridge.TryEnqueueHumanOrder(new EntityKey(10), OrderKind.Hold, simTime: 0), Is.False);
        Assert.That(bridge.Orchestrator.DecisionLog.PlayerOrders, Is.Empty);
        Assert.That(((HumanController)unit.Target.Slot.Active!).PendingOrderCount, Is.EqualTo(0));
    }

    [Test]
    public void C2PlayerCommandBridge_TryIssue_refuses_with_REPLAY_ATTACHED()
    {
        var bridge = new DelegationBridge(42, mvpEngagement: false);
        var unit = bridge.Registry.RegisterUnit(new EntityKey(1), "u1");
        unit.Target.Slot.SetActive(new HumanController());
        bridge.AttachReplayViewer = true;

        Assert.That(
            C2PlayerCommandBridge.TryIssue(bridge, new EntityKey(1), "hold", 1, out var reason),
            Is.False);
        Assert.That(reason, Is.EqualTo(C2PlayerCommandBridge.ReasonReplayAttached));
        Assert.That(bridge.Orchestrator.DecisionLog.PlayerOrders, Is.Empty);
    }

    [TestCase("hold", OrderKind.Hold)]
    [TestCase("rtb", OrderKind.ReturnToBase)]
    [TestCase("abort_launch", OrderKind.AbortLaunchAircraft)]
    [TestCase("abort_boat_launch", OrderKind.AbortBoatLaunch)]
    public void Hol10_override_commands_require_human_control(string commandId, OrderKind expectedKind)
    {
        var agentBridge = BridgeWithAssignedAgent(out var agentUnit, out _);
        Assert.That(
            C2PlayerCommandBridge.TryIssue(agentBridge, new EntityKey(1), commandId, 1, out var agentReason),
            Is.False);
        Assert.That(agentReason, Is.EqualTo(C2PlayerCommandBridge.ReasonNotHumanControl));
        Assert.That(agentBridge.Orchestrator.DecisionLog.PlayerOrders, Is.Empty);
        Assert.That(agentUnit.Slot.Active, Is.InstanceOf<AgentController>());

        var humanBridge = new DelegationBridge(42, mvpEngagement: false);
        var humanUnit = humanBridge.Registry.RegisterUnit(new EntityKey(1), "u1");
        humanUnit.Target.Slot.SetActive(new HumanController());

        Assert.That(
            C2PlayerCommandBridge.TryIssue(humanBridge, new EntityKey(1), commandId, 1, out var humanReason),
            Is.True);
        Assert.That(humanReason, Is.Null);
        Assert.That(humanBridge.Orchestrator.DecisionLog.PlayerOrders, Has.Count.EqualTo(1));
        Assert.That(humanBridge.Orchestrator.DecisionLog.PlayerOrders[0].Kind, Is.EqualTo(expectedKind));
    }

    [Test]
    public void Bridge_take_and_release_round_trip_resumes_same_agent()
    {
        var bridge = BridgeWithAssignedAgent(out var unit, out var agent);

        Assert.That(bridge.TryTakeDirectControl(new EntityKey(1), simTime: 1), Is.True);
        Assert.That(unit.Slot.Active, Is.InstanceOf<HumanController>());
        Assert.That(unit.Slot.SuspendedAgent, Is.SameAs(agent));

        Assert.That(bridge.TryReleaseDirectControl(new EntityKey(1), simTime: 2), Is.True);
        Assert.That(unit.Slot.Active, Is.SameAs(agent));
        Assert.That(unit.Slot.SuspendedAgent, Is.Null);
    }

    private static DelegationBridge BridgeWithAssignedAgent(out UnitTarget unit, out AgentController agent)
    {
        var bridge = new DelegationBridge(1, mvpEngagement: false);
        var binding = bridge.Registry.RegisterUnit(new EntityKey(1), "u1");
        unit = (UnitTarget)binding.Target;
        agent = bridge.Orchestrator.CreateAgent(
            new AgentId("a1"),
            PersonalityCatalog.All[0].Traits,
            AutonomyLevel.FullAutonomous);
        bridge.Orchestrator.AssignAgentToTarget(agent, unit, EffectivePolicy.DefaultFree);
        return bridge;
    }
}
