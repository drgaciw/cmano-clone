namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>platform_export_xlsx</c>.</summary>
public sealed class PlatformExportXlsxCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "platform_export_xlsx";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_export_xlsx [--db <catalog.db>] --out <path> [--snapshot <id>] [--tl-tier TL-0..TL-5] [--io closedxml|canonical]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["platform_export_xlsx"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunPlatformExportXlsx(args);
    }

    private static int RunPlatformExportXlsx(string[] args)
    {
        var db = CliArgParser.GetFlag(args, "--db");
        var outPath = CliArgParser.GetFlag(args, "--out") ?? CliArgParser.GetFlag(args, "--output");
        var snapshotId = CliArgParser.GetFlag(args, "--snapshot") ?? CliArgParser.GetFlag(args, "--snapshot-id") ?? string.Empty;
        var ioFlag = CliArgParser.GetFlag(args, "--io");
        var tlTier = CliArgParser.GetFlag(args, "--tl-tier") ?? CliArgParser.GetFlag(args, "--tlTier");
        return PlatformExportXlsxCommand.Run(db, outPath ?? string.Empty, snapshotId, ioFlag, Console.Out, tlTier);
    }
}
