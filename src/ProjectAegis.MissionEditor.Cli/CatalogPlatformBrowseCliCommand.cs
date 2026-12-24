namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_platform_browse</c>.</summary>
public sealed class CatalogPlatformBrowseCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_platform_browse";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_platform_browse [--db <catalog.db>] [--max-records N]",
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
        return RunCatalogPlatformBrowse(args);
    }

    private static int RunCatalogPlatformBrowse(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var maxRecords = CliArgParser.GetIntFlag(args, "--max-records", 0);
        return CatalogPlatformBrowseCommand.Run(
            db,
            Console.Out,
            maxRecords > 0 ? maxRecords : null);
    }
}
