namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_write_propose</c>.</summary>
public sealed class CatalogWriteProposeCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_write_propose";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_write_propose --db <catalog.db> --platform P --sensor S --base-pd 0.7",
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
        return RunCatalogWritePropose(args);
    }

    private static int RunCatalogWritePropose(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var platform = CliArgParser.GetFlag(args, "--platform");
        var sensor = CliArgParser.GetFlag(args, "--sensor");
        var basePd = CliArgParser.GetDoubleFlag(args, "--base-pd", -1);
        if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(platform) ||
            string.IsNullOrWhiteSpace(sensor) || basePd < 0)
        {
            Console.Error.WriteLine("catalog_write_propose requires --db --platform --sensor --base-pd");
            return 1;
        }

        return CatalogWriteProposeCommand.Run(db, platform, sensor, basePd, Console.Out);
    }
}
