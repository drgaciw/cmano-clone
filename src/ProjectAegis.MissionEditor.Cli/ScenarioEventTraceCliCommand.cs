namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_event_trace</c>.</summary>
public sealed class ScenarioEventTraceCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_event_trace";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_event_trace --path <scenario.json> [--event ID]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_event_trace"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioEventTrace(args);
    }

    private static int RunScenarioEventTrace(string[] args)
    {
        // S84-01: delegate to dedicated ScenarioEventTraceCommand for AC-7 structured unmet_conditions JSON.
        // Cites: sprint-84-event-debugger.md, kickoff, roadmap-execute-plan-07042026.md, qa-plan unit#7.
        return ScenarioEventTraceCommand.Run(args, Console.Out, Console.Error);
    }
}
