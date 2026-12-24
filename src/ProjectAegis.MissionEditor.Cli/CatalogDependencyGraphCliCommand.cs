namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_dependency_graph</c>.</summary>
public sealed class CatalogDependencyGraphCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_dependency_graph";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_dependency_graph [--db <catalog.db>]",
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
        return RunCatalogDependencyGraph(args);
    }

    private static int RunCatalogDependencyGraph(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
        {
            CatalogDependencyGraphCommand.PrintHelp(Console.Out);
            return 0;
        }

        var db = CliArgParser.GetFlag(args, "--db");
        try
        {
            return CatalogDependencyGraphCommand.Run(db, Console.Out);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            CatalogDependencyGraphCommand.PrintHelp(Console.Error);
            return 1;
        }
    }
}
