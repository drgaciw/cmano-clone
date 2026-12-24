namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>event_add</c>.</summary>
public sealed class EventAddCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "event_add";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = ["event_update"];

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_add --path <scenario.json> --edit-version N --id <id> --trigger TYPE [--condition Type[:UnitId[:ZoneId]]]* [--action Type[:UnitId]]*",
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_update --path <scenario.json> --edit-version N --id <id> --trigger TYPE [...]  (alias of event_add upsert)",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["event_add", "event_update"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunEventAdd(args);
    }

    private static int RunEventAdd(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var eventId = CliArgParser.GetFlag(args, "--id");
        var trigger = CliArgParser.GetFlag(args, "--trigger");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(eventId) ||
            string.IsNullOrWhiteSpace(trigger) ||
            editVersion < 0)
        {
            Console.Error.WriteLine(
                "event_add requires --path --edit-version --id --trigger TYPE [--condition Type[:UnitId[:ZoneId]]]* [--action Type[:UnitId]]*");
            return 1;
        }

        try
        {
            var conditions = CliArgParser.GetRepeated(args, "--condition")
                .Select(EventAddCommand.ParseCondition)
                .ToArray();
            var actions = CliArgParser.GetRepeated(args, "--action")
                .Select(EventAddCommand.ParseAction)
                .ToArray();
            return EventAddCommand.Run(path, editVersion, eventId, trigger, conditions, actions, Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_EVENT_TOKEN", ex.Message);
        }
    }
}
