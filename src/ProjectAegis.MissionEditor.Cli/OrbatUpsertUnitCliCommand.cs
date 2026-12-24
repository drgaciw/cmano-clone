namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>orbat_upsert_unit</c>.</summary>
public sealed class OrbatUpsertUnitCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "orbat_upsert_unit";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- orbat_upsert_unit --path <scenario.json> --edit-version N --id <id> --side S --platform P --lat LAT --lon LON",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["orbat_upsert_unit"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunOrbatUpsertUnit(args);
    }

    private static int RunOrbatUpsertUnit(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var unitId = CliArgParser.GetFlag(args, "--id");
        var sideId = CliArgParser.GetFlag(args, "--side");
        var platformId = CliArgParser.GetFlag(args, "--platform");
        var latRaw = CliArgParser.GetFlag(args, "--lat");
        var lonRaw = CliArgParser.GetFlag(args, "--lon");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(unitId) ||
            string.IsNullOrWhiteSpace(sideId) ||
            string.IsNullOrWhiteSpace(platformId) ||
            string.IsNullOrWhiteSpace(latRaw) ||
            string.IsNullOrWhiteSpace(lonRaw) ||
            editVersion < 0 ||
            !double.TryParse(latRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(lonRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
        {
            Console.Error.WriteLine("orbat_upsert_unit requires --path --edit-version --id --side --platform --lat --lon");
            return 1;
        }

        return OrbatUpsertUnitCommand.Run(path, editVersion, unitId, sideId, platformId, lat, lon, Console.Out);
    }
}
