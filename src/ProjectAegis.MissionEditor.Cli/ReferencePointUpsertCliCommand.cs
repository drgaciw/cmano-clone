namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>reference_point_upsert</c>.</summary>
public sealed class ReferencePointUpsertCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "reference_point_upsert";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- reference_point_upsert --path <scenario.json> --edit-version N --id <id> --type point|line|polygon|circle [--latlon lat,lon]+ [--radius-nm N]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["reference_point_upsert"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunReferencePointUpsert(args);
    }

    private static int RunReferencePointUpsert(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var id = CliArgParser.GetFlag(args, "--id");
        var type = CliArgParser.GetFlag(args, "--type");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(id) ||
            string.IsNullOrWhiteSpace(type) ||
            editVersion < 0)
        {
            Console.Error.WriteLine("reference_point_upsert requires --path --edit-version --id --type [--latlon lat,lon]+ [--radius-nm N]");
            return 1;
        }

        double? radiusNm = null;
        var radiusRaw = CliArgParser.GetFlag(args, "--radius-nm");
        if (!string.IsNullOrWhiteSpace(radiusRaw))
        {
            if (!double.TryParse(
                    radiusRaw,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var parsedRadius))
            {
                Console.Error.WriteLine("reference_point_upsert --radius-nm must be a number");
                return 1;
            }

            radiusNm = parsedRadius;
        }

        try
        {
            var geometry = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--latlon"));
            return ReferencePointUpsertCommand.Run(path, editVersion, id, type, geometry, radiusNm, Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_GEOMETRY", ex.Message);
        }
    }
}
