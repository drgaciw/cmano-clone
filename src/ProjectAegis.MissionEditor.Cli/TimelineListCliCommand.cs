namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>timeline_list</c>.</summary>
public sealed class TimelineListCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "timeline_list";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- timeline_list",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["timeline_list"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunTimelineList(args);
    }

    private static int RunTimelineList(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("timeline_list requires --path");
            return 1;
        }

        return TimelineListCommand.Run(path, Console.Out);
    }
}
