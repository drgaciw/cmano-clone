namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>timeline_upsert</c>.</summary>
public sealed class TimelineUpsertCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "timeline_upsert";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- timeline_upsert",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["timeline_upsert"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunTimelineUpsert(args);
    }

    private static int RunTimelineUpsert(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--mission");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        var tickRaw = CliArgParser.GetFlag(args, "--tick");
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(missionId) ||
            editVersion < 0 ||
            string.IsNullOrWhiteSpace(tickRaw) ||
            !int.TryParse(tickRaw, out var tick))
        {
            Console.Error.WriteLine("timeline_upsert requires --path --edit-version --mission --tick N");
            return 1;
        }

        return TimelineUpsertCommand.Run(path, editVersion, missionId, tick, Console.Out);
    }
}
