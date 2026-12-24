namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>orbat_clone_unit</c>.</summary>
public sealed class OrbatCloneUnitCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "orbat_clone_unit";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- orbat_clone_unit --path <scenario.json> --edit-version N --source SRC --id <id> --lat LAT --lon LON",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["orbat_clone_unit"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunOrbatCloneUnit(args);
    }

    private static int RunOrbatCloneUnit(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var sourceId = CliArgParser.GetFlag(args, "--source");
        var unitId = CliArgParser.GetFlag(args, "--id");
        var latRaw = CliArgParser.GetFlag(args, "--lat");
        var lonRaw = CliArgParser.GetFlag(args, "--lon");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(sourceId) ||
            string.IsNullOrWhiteSpace(unitId) ||
            string.IsNullOrWhiteSpace(latRaw) ||
            string.IsNullOrWhiteSpace(lonRaw) ||
            editVersion < 0 ||
            !double.TryParse(latRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(lonRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
        {
            Console.Error.WriteLine("orbat_clone_unit requires --path --edit-version --source --id --lat --lon");
            return 1;
        }

        return OrbatCloneUnitCommand.Run(path, editVersion, sourceId, unitId, lat, lon, Console.Out);
    }
}
