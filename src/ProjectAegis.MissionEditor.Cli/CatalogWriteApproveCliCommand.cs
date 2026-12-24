namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_write_approve</c>.</summary>
public sealed class CatalogWriteApproveCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_write_approve";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_write_approve --db <catalog.db> --batch <batchId> [--enable-balance-drift]",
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
        return RunCatalogWriteApprove(args);
    }

    private static int RunCatalogWriteApprove(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var batch = CliArgParser.GetFlag(args, "--batch");
        if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(batch))
        {
            Console.Error.WriteLine("catalog_write_approve requires --db --batch");
            return 1;
        }

        var snapshotId = CliArgParser.GetFlag(args, "--snapshot-id");
        var releaseVersion = CliArgParser.GetFlag(args, "--release-version");
        var enableBalanceDrift = args.Contains("--enable-balance-drift", StringComparer.Ordinal);
        return CatalogWriteApproveCommand.Run(
            db,
            batch,
            Console.Out,
            snapshotId,
            releaseVersion,
            enableBalanceDrift);
    }

    // --- scenario editor requirements verbs (thin shells for AC2/AC3/AC4) ---
}
