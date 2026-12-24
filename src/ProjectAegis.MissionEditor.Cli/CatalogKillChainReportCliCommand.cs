namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_kill_chain_report</c>.</summary>
public sealed class CatalogKillChainReportCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_kill_chain_report";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_kill_chain_report [--db <catalog.db>]",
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
        return RunCatalogKillChainReport(args);
    }

    private static int RunCatalogKillChainReport(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
        {
            CatalogKillChainReportCommand.PrintHelp(Console.Out);
            return 0;
        }

        var db = CliArgParser.GetFlag(args, "--db");
        try
        {
            return CatalogKillChainReportCommand.Run(db, Console.Out);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            CatalogKillChainReportCommand.PrintHelp(Console.Error);
            return 1;
        }
    }
}
