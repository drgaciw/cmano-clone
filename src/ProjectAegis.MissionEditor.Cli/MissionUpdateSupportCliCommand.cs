namespace ProjectAegis.MissionEditor.Cli;

using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>mission_update_support</c>.</summary>
public sealed class MissionUpdateSupportCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_update_support";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_support --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--role Tanker|AEW|EW] [--wp lat,lon]+",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_update_support"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionUpdateSupport(args);
    }

    private static int RunMissionUpdateSupport(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_update_support requires --path --edit-version --id [--unit U]+ [--role R] [--wp lat,lon]+");
            return 1;
        }

        try
        {
            var zoneArgs = CliArgParser.GetRepeated(args, "--wp");
            IReadOnlyList<ScenarioWaypointDto>? zone = zoneArgs.Count > 0
                ? CliArgParser.ParseWaypoints(zoneArgs)
                : null;
            return MissionUpdateSupportCommand.Run(
                path,
                editVersion,
                missionId,
                CliArgParser.GetRepeated(args, "--unit"),
                CliArgParser.GetFlag(args, "--role"),
                zone,
                Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
        }
    }
}
