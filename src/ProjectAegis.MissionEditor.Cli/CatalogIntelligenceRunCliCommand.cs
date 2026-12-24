namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_intelligence_run</c>.</summary>
public sealed class CatalogIntelligenceRunCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_intelligence_run";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_intelligence_run [--db <catalog.db>]",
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
        return RunCatalogIntelligence(args);
    }

    private static int RunCatalogIntelligence(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        return CatalogIntelligenceRunCommand.Run(db, Console.Out);
    }
}
