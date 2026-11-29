using NUnit.Framework;
using ProjectAegis.Delegation.Core;
using ProjectAegis.Delegation.Decision;
using ProjectAegis.Delegation.UnityAdapter.Bridge;
using ProjectAegis.Delegation.UnityAdapter.Presentation;
using ProjectAegis.Sim.Policy;

namespace ProjectAegis.Delegation.UnityAdapter.Tests.Presentation;

/// <summary>Regression coverage for the selected-unit dropped-bark presentation cache.</summary>
[TestFixture]
public sealed class RightUnitDroppedBarkCacheTests
{
    [Test]
    public void Right_unit_host_reads_dropped_barks_without_orchestrator_access()
    {
        var source = UiIaSourceReader.ReadRuntime("RightUnitPanelHost.cs");

        Assert.That(source, Does.Not.Contain("Bridge.Orchestrator"));
    }

    [Test]
    public void Unchanged_log_reuses_bark()
    {
        var bridge = new DelegationBridge(42, mvpEngagement: false);
        AppendDrop(bridge, "u1", FireAbortReason.WeaponsTight);
        var cache = new RightUnitDroppedBarkCache();
        var dropped = cache.Project(bridge, "u1");
        var repeated = cache.Project(bridge, "u1");

        Assert.That(dropped, Is.Not.Null);
        Assert.That(repeated, Is.SameAs(dropped));
        Assert.That(repeated!.Kind, Is.EqualTo(CommitBarkKind.Dropped));
    }

    [Test]
    public void Appended_drop_invalidates_cached_bark()
    {
        var bridge = new DelegationBridge(42, mvpEngagement: false);
        var cache = new RightUnitDroppedBarkCache();
        Assert.That(cache.Project(bridge, "u1"), Is.Null);
        AppendDrop(bridge, "u1", FireAbortReason.WeaponsTight);
        var first = cache.Project(bridge, "u1");
        AppendDrop(bridge, "u1", FireAbortReason.RoeHoldFire);

        var latest = cache.Project(bridge, "u1");

        Assert.That(latest, Is.Not.Null);
        Assert.That(latest, Is.Not.SameAs(first));
        Assert.That(latest!.ReasonCode, Is.Not.EqualTo(first!.ReasonCode));
    }

    [Test]
    public void Selection_change_and_missing_inputs_do_not_leak_another_units_bark()
    {
        var bridge = new DelegationBridge(42, mvpEngagement: false);
        AppendDrop(bridge, "u1", FireAbortReason.WeaponsTight);
        var cache = new RightUnitDroppedBarkCache();

        Assert.That(cache.Project(bridge, "u1"), Is.Not.Null);
        Assert.That(cache.Project(bridge, "u2"), Is.Null);
        Assert.That(cache.Project(bridge, "u1")!.UnitId, Is.EqualTo("u1"));
        Assert.That(cache.Project(bridge, null), Is.Null);
        Assert.That(cache.Project(bridge, " "), Is.Null);
        Assert.That(cache.Project(null, "u1"), Is.Null);
    }

    [Test]
    public void Replaced_bridge_with_matching_log_tail_invalidates_cached_bark()
    {
        var firstBridge = new DelegationBridge(42, mvpEngagement: false);
        var secondBridge = new DelegationBridge(42, mvpEngagement: false);
        AppendDrop(firstBridge, "u1", FireAbortReason.WeaponsTight);
        AppendDrop(secondBridge, "u1", FireAbortReason.RoeHoldFire);
        var cache = new RightUnitDroppedBarkCache();
        var first = cache.Project(firstBridge, "u1");

        var latest = cache.Project(secondBridge, "u1");

        Assert.That(latest, Is.Not.Null);
        Assert.That(latest!.ReasonCode, Is.Not.EqualTo(first!.ReasonCode));
    }

    private static void AppendDrop(DelegationBridge bridge, string unitId, FireAbortReason reason)
    {
        bridge.Orchestrator.DecisionLog.Append(OrderLogEntryFactories.FromPolicyDenial(
            new PolicyDenialRecord(0, 5.0, 50, new AgentId("a1"), new TargetId(unitId), 1, reason, OrderKind.Engage)));
    }
}
