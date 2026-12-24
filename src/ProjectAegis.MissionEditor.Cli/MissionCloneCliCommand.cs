namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_clone</c>.</summary>
public sealed class MissionCloneCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_clone";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_clone --path <scenario.json> --edit-version N --source SRC --id <id>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_clone"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionClone(args);
    }

    private static int RunMissionClone(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var sourceId = CliArgParser.GetFlag(args, "--source");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(sourceId) ||
            string.IsNullOrWhiteSpace(missionId) ||
            editVersion < 0)
        {
            Console.Error.WriteLine("mission_clone requires --path --edit-version --source --id");
            return 1;
        }

        return MissionCloneCommand.Run(path, editVersion, sourceId, missionId, Console.Out);
    }
}
