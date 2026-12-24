namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 MCP-only manifest entry <c>osint_get_proposal_detail</c> (not a CLI verb).</summary>
public sealed class OsintGetProposalDetailCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_get_proposal_detail";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["osint_get_proposal_detail"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => false;

    /// <inheritdoc />
    public int Execute(string[] args) => 1;
}
