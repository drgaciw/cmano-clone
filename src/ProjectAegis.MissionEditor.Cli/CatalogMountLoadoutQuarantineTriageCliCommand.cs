namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_mount_loadout_quarantine_triage</c>.</summary>
public sealed class CatalogMountLoadoutQuarantineTriageCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_mount_loadout_quarantine_triage";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_mount_loadout_quarantine_triage --db <catalog.db> [--entity platform|submarine|facility] [--propose-json <path>] [--apply]",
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
        return RunMountLoadoutQuarantineTriage(args);
    }

    private static int RunMountLoadoutQuarantineTriage(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        if (string.IsNullOrWhiteSpace(db))
        {
            Console.Error.WriteLine("catalog_mount_loadout_quarantine_triage requires --db");
            return 1;
        }

        var entity = CliArgParser.GetFlag(args, "--entity");
        var proposeJson = CliArgParser.GetFlag(args, "--propose-json");
        var dryRun = !args.Contains("--apply", StringComparer.Ordinal);
        return MountLoadoutQuarantineTriageCommand.Run(db, dryRun, entity, proposeJson, Console.Out);
    }
}
