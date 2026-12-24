namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>event_delete</c>.</summary>
public sealed class EventDeleteCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "event_delete";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_delete --path <scenario.json> --edit-version N --id <id>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["event_delete"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunEventDelete(args);
    }

    private static int RunEventDelete(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var eventId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(eventId) || editVersion < 0)
        {
            Console.Error.WriteLine("event_delete requires --path --edit-version --id");
            return 1;
        }

        return EventDeleteCommand.Run(path, editVersion, eventId, Console.Out);
    }
}
