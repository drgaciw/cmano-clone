namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>timeline_delete</c>.</summary>
public sealed class TimelineDeleteCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "timeline_delete";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- timeline_delete",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["timeline_delete"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunTimelineDelete(args);
    }

    private static int RunTimelineDelete(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--mission");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("timeline_delete requires --path --edit-version --mission");
            return 1;
        }

        return TimelineDeleteCommand.Run(path, editVersion, missionId, Console.Out);
    }
}
