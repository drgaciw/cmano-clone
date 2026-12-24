namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_update_patrol</c>.</summary>
public sealed class MissionUpdatePatrolCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_update_patrol";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_patrol --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--wp lat,lon]+",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_update_patrol"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionUpdatePatrol(args);
    }

    private static int RunMissionUpdatePatrol(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_update_patrol requires --path --edit-version --id [--unit U]+ [--wp lat,lon]+");
            return 1;
        }

        try
        {
            var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
            return MissionUpdatePatrolCommand.Run(
                path,
                editVersion,
                missionId,
                CliArgParser.GetRepeated(args, "--unit"),
                zone.Count > 0 ? zone : null,
                Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
        }
    }
}
