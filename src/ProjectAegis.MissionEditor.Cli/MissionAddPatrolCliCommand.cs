namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_add_patrol</c>.</summary>
public sealed class MissionAddPatrolCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_add_patrol";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_patrol --path <scenario.json> --edit-version N --id <id> --unit U --wp lat,lon --wp lat,lon --wp lat,lon  (patrol zone needs \u00e2\u0089\u00a53 waypoints)",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_add_patrol"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionAddPatrol(args);
    }

    private static int RunMissionAddPatrol(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_add_patrol requires --path --edit-version --id [--unit U]+ [--wp lat,lon]+");
            return 1;
        }

        try
        {
            var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
            return MissionAddPatrolCommand.Run(
                path,
                editVersion,
                missionId,
                CliArgParser.GetRepeated(args, "--unit"),
                zone,
                Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
        }
    }
}
