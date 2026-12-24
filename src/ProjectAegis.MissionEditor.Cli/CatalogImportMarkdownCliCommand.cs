namespace ProjectAegis.MissionEditor.Cli;

using Data.Import;

/// <summary>ADR-035 module for CLI command <c>catalog_import_markdown</c>.</summary>
public sealed class CatalogImportMarkdownCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_import_markdown";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_import_markdown --db <catalog.db> --markdown <path.md> [--entity sensor|weapon|platform|aircraft|submarine|facility|ground-unit] [--weapon <weapon.md>] [--map-baltic-platform-ids] [--max-records N] [--chunk-size 500] [--report-out report.json]",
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
        return RunCatalogImportMarkdown(args);
    }

    private static int RunCatalogImportMarkdown(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var markdown = CliArgParser.GetFlag(args, "--markdown");
        if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(markdown))
        {
            Console.Error.WriteLine("catalog_import_markdown requires --db --markdown");
            return 1;
        }

        var maxRecordsRaw = CliArgParser.GetFlag(args, "--max-records");
        int? maxRecords = int.TryParse(maxRecordsRaw, out var max) ? max : null;
        var chunkSize = CliArgParser.GetIntFlag(args, "--chunk-size", CmoMarkdownImportProposer.DefaultChunkSize);
        var reportOut = CliArgParser.GetFlag(args, "--report-out");
        var entityRaw = CliArgParser.GetFlag(args, "--entity");
        var weaponMarkdown = CliArgParser.GetFlag(args, "--weapon");
        var mapBaltic = args.Any(a => a.Equals("--map-baltic-platform-ids", StringComparison.Ordinal));
        try
        {
            var entity = CatalogImportMarkdownCommand.ParseEntity(entityRaw);
            return CatalogImportMarkdownCommand.Run(
                db,
                markdown,
                maxRecords,
                chunkSize,
                Console.Out,
                reportOut,
                entity,
                mapBaltic,
                weaponMarkdown);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
