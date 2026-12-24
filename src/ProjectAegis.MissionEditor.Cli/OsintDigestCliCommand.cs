namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 MCP-only manifest entry <c>osint_digest</c> (not a CLI verb).</summary>
public sealed class OsintDigestCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_digest";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["osint_digest"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => false;

    /// <inheritdoc />
    public int Execute(string[] args) => 1;
}
