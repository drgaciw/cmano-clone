namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 MCP-only manifest entry <c>osint_submit_review_decision</c> (not a CLI verb).</summary>
public sealed class OsintSubmitReviewDecisionCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_submit_review_decision";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["osint_submit_review_decision"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => false;

    /// <inheritdoc />
    public int Execute(string[] args) => 1;
}
