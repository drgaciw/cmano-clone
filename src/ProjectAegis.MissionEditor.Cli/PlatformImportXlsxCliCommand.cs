namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>platform_import_xlsx</c>.</summary>
public sealed class PlatformImportXlsxCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "platform_import_xlsx";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_import_xlsx --db <catalog.db> --in <workbook> [--io closedxml|canonical]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["platform_import_xlsx"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunPlatformImportXlsx(args);
    }

    private static int RunPlatformImportXlsx(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var inPath = CliArgParser.GetFlag(args, "--in") ?? CliArgParser.GetFlag(args, "--input");
        var actorType = CliArgParser.GetFlag(args, "--actor-type") ?? "cli";
        var actorId = CliArgParser.GetFlag(args, "--actor-id") ?? "mission-editor";
        if (string.IsNullOrWhiteSpace(db))
        {
            Console.Error.WriteLine("platform_import_xlsx requires --db <catalog.db> [--in <workbook.xlsx>]");
            return 1;
        }

        var ioFlag = CliArgParser.GetFlag(args, "--io");
        return PlatformImportXlsxCommand.Run(db, inPath ?? string.Empty, actorType, actorId, ioFlag, Console.Out);
    }
}
