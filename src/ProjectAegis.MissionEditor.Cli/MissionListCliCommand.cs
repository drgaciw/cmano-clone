namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_list</c>.</summary>
public sealed class MissionListCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_list";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_list --path <scenario.json> [--type T] [--side S] [--status Assigned|Unassigned]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_list"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionList(args);
    }

    private static int RunMissionList(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("mission_list requires --path [--type T] [--side S] [--status Assigned|Unassigned]");
            return 1;
        }

        return MissionListCommand.Run(
            path,
            CliArgParser.GetFlag(args, "--type"),
            CliArgParser.GetFlag(args, "--side"),
            CliArgParser.GetFlag(args, "--status"),
            Console.Out);
    }
}
