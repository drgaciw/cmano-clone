namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>osint_staging_review</c>.</summary>
public sealed class OsintStagingReviewCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "osint_staging_review";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- osint_staging_review --db <catalog.db> [--approve <batchId>]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunOsintStagingReview(args);
    }

    private static int RunOsintStagingReview(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var approve = CliArgParser.GetFlag(args, "--approve");
        if (string.IsNullOrWhiteSpace(db))
        {
            Console.Error.WriteLine("osint_staging_review requires --db <catalog.db> [--approve <batchId>]");
            return 1;
        }
        return OsintStagingReviewCommand.Run(db, approve, Console.Out);
    }
}
