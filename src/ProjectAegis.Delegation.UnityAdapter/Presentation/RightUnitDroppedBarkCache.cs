using ProjectAegis.Delegation.UnityAdapter.Bridge;

namespace ProjectAegis.Delegation.UnityAdapter.Presentation;

/// <summary>
/// Caches the selected unit's dropped bark behind the presentation boundary
/// (ADR-010 §2–3, ADR-007, ADR-001). Unchanged logs do not rebuild historical barks.
/// </summary>
public sealed class RightUnitDroppedBarkCache
{
    private DelegationBridge? _bridge;
    private string? _selectedUnitId;
    private int _entryCount = -1;
    private ulong _lastSequenceId;
    private CommitRefusalBark? _bark;

    /// <summary>
    /// Returns the latest dropped bark, reprojecting only when the bridge, selection,
    /// or append-only decision-log tail changes. Refusal feedback stays separate from this cache.
    /// </summary>
    public CommitRefusalBark? Project(DelegationBridge? bridge, string? selectedUnitId)
    {
        if (bridge is null || string.IsNullOrWhiteSpace(selectedUnitId))
        {
            return null;
        }

        var entries = bridge.Orchestrator.DecisionLog.ChronologicalEntries();
        var entryCount = entries.Count;
        var lastSequenceId = entryCount == 0 ? 0UL : entries[entryCount - 1].SequenceId;
        if (!ReferenceEquals(_bridge, bridge)
            || !string.Equals(_selectedUnitId, selectedUnitId, StringComparison.Ordinal)
            || _entryCount != entryCount
            || _lastSequenceId != lastSequenceId)
        {
            _bark = RightUnitCommitProjection.ProjectLatestDroppedBark(bridge, selectedUnitId);
            _bridge = bridge;
            _selectedUnitId = selectedUnitId;
            _entryCount = entryCount;
            _lastSequenceId = lastSequenceId;
        }

        return _bark;
    }
}
