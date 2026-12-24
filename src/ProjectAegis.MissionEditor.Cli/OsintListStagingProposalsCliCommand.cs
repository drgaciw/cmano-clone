namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 MCP-only manifest entry <c>osint_list_staging_proposals</c> (not a CLI verb).</summary>
public sealed class OsintListStagingProposalsCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_list_staging_proposals";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["osint_list_staging_proposals"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => false;

    /// <inheritdoc />
    public int Execute(string[] args) => 1;
}
