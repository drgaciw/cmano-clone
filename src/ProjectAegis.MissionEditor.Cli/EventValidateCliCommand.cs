namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>event_validate</c>.</summary>
public sealed class EventValidateCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "event_validate";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_validate --path <scenario.json> --id <id>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["event_validate"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunEventValidate(args);
    }

    private static int RunEventValidate(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var eventId = CliArgParser.GetFlag(args, "--id");
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(eventId))
        {
            Console.Error.WriteLine("event_validate requires --path --id");
            return 1;
        }

        return EventValidateCommand.Run(path, eventId, Console.Out);
    }
}
