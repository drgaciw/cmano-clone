namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_link_report</c>.</summary>
public sealed class CatalogLinkReportCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_link_report";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_link_report [--db <catalog.db>]",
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
        return RunCatalogLinkReport(args);
    }

    private static int RunCatalogLinkReport(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
        {
            CatalogLinkReportCommand.PrintHelp(Console.Out);
            return 0;
        }

        var db = CliArgParser.GetFlag(args, "--db");
        try
        {
            return CatalogLinkReportCommand.Run(db, Console.Out);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            CatalogLinkReportCommand.PrintHelp(Console.Error);
            return 1;
        }
    }
}
