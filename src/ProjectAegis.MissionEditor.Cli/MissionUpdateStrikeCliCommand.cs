namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_update_strike</c>.</summary>
public sealed class MissionUpdateStrikeCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_update_strike";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_strike --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--target T]+",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_update_strike"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionUpdateStrike(args);
    }

    private static int RunMissionUpdateStrike(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_update_strike requires --path --edit-version --id [--unit U]+ [--target T]+");
            return 1;
        }

        return MissionUpdateStrikeCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            CliArgParser.GetRepeated(args, "--target"),
            Console.Out);
    }
}
