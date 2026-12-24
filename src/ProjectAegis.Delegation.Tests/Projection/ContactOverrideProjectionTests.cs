namespace ProjectAegis.Delegation.Tests.Projection;

using NUnit.Framework;
using ProjectAegis.Delegation.Decision;
using ProjectAegis.Delegation.Projection;

[TestFixture]
public sealed class ContactOverrideProjectionTests
{
    [Test]
    public void Project_null_or_empty_returns_empty_snapshot()
    {
        Assert.That(ContactOverrideProjection.Project((DecisionLog?)null).Overrides, Is.Empty);
        Assert.That(ContactOverrideProjection.Project(new DecisionLog()).Overrides, Is.Empty);
        Assert.That(ContactOverrideSnapshot.Empty.Find("c1"), Is.Null);
    }

    [Test]
    public void Project_folds_reclassify_and_drop_chronologically_and_supports_reclassify_after_drop()
    {
        var log = new DecisionLog();
        log.AppendContactOverride(new ContactOverrideRecord(
            0, 1.0, 1, "c1", ContactOverrideAction.Reclassify, "Hostile", "Neutral"));
        log.AppendContactOverride(new ContactOverrideRecord(
            0, 2.0, 2, "c1", ContactOverrideAction.Drop, "Neutral", "Dropped"));

        var afterDrop = ContactOverrideProjection.Project(log);
        var entryAfterDrop = afterDrop.Find("c1");
        Assert.That(entryAfterDrop, Is.Not.Null);
        Assert.That(entryAfterDrop!.IsDropped, Is.True);
        Assert.That(entryAfterDrop.LastSimTick, Is.EqualTo(2UL));
        Assert.That(entryAfterDrop.LastSequenceId, Is.GreaterThan(0UL));
        Assert.That(entryAfterDrop.StatusLabel, Is.EqualTo("OVERRIDE: DROPPED (operator)"));
        Assert.That(afterDrop.ToDroppedContactIds(), Does.Contain("c1"));

        log.AppendContactOverride(new ContactOverrideRecord(
            0, 3.0, 3, "c1", ContactOverrideAction.Reclassify, "Dropped", "Friendly"));

        var afterRestore = ContactOverrideProjection.Project(log);
        var entryAfterRestore = afterRestore.Find("c1");
        Assert.That(entryAfterRestore, Is.Not.Null);
        Assert.That(entryAfterRestore!.IsDropped, Is.False);
        Assert.That(entryAfterRestore.AffiliationOverride, Is.EqualTo("Friendly"));
        Assert.That(entryAfterRestore.LastSimTick, Is.EqualTo(3UL));
        Assert.That(entryAfterRestore.LastSequenceId, Is.GreaterThan(entryAfterDrop.LastSequenceId));
        Assert.That(entryAfterRestore.StatusLabel, Is.EqualTo("OVERRIDE: RECLASSIFIED → Friendly"));
        Assert.That(afterRestore.ToDroppedContactIds(), Does.Not.Contain("c1"));
        Assert.That(afterRestore.ToAffiliationMap()["c1"], Is.EqualTo("Friendly"));
    }
}
