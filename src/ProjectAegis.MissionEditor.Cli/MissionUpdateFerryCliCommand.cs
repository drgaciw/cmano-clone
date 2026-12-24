namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_update_ferry</c>.</summary>
public sealed class MissionUpdateFerryCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_update_ferry";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_ferry --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--destination D]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_update_ferry"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionUpdateFerry(args);
    }

    private static int RunMissionUpdateFerry(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_update_ferry requires --path --edit-version --id [--unit U]+ [--destination D]");
            return 1;
        }

        return MissionUpdateFerryCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            CliArgParser.GetFlag(args, "--destination"),
            Console.Out);
    }
}
