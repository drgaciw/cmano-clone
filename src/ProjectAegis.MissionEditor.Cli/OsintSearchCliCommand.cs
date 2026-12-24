namespace ProjectAegis.MissionEditor.Cli;

using Data.Osint;
using Data.Osint.Connectors;

/// <summary>ADR-035 module for CLI command <c>osint_search</c>.</summary>
public sealed class OsintSearchCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_search";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- osint_search [--db <fixture.json>]  # S21 MCP search_osint",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["osint_search"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunOsintSearch(args);
    }

    private static int RunOsintSearch(string[] args)
    {
        // S20-01 / S21: osint_search using real fixture (data/osint_facts.json) + FileOsintConnector + runner.
        // Prefer the committed real fixture for CLI/MCP fallback; --db <path> overrides only if exists.
        // Graceful: missing fixture -> File returns empty (deterministic). All connectors implement IOsintConnector.
        var overrideDb = CliArgParser.GetFlag(args, "--db");
        string fixturePath = Path.Combine("data", "osint_facts.json");
        IOsintConnector conn;
        if (!string.IsNullOrWhiteSpace(overrideDb) && File.Exists(overrideDb))
        {
            conn = new FileOsintConnector(overrideDb);
        }
        else
        {
            conn = new FileOsintConnector(fixturePath); // real fixture (or empty if absent)
        }
        var runner = new OsintDigestRunner();
        var (proposals, logOnly) = runner.Run(conn.Fetch());
        return McpToolResult.WriteOk(Console.Out, new
        {
            ok = true,
            proposals = proposals.Select(p => new { p.CanonicalId, p.SourceUrl, p.RelevanceScore, p.Snippet }).ToArray(),
            logOnlyCount = logOnly.Length
        });
    }

    // Similar minimal for other S21 MCP tools (osint_digest, list_staging, detail, submit) can delegate to existing runner/OsintStagingReviewCommand
    // For brevity in S21, osint_list_staging_proposals etc reuse OsintStagingReviewCommand.Run pattern.
}
