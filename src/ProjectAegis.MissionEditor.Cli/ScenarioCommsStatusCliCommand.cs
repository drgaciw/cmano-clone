namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_comms_status</c>.</summary>
public sealed class ScenarioCommsStatusCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_comms_status";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_comms_status --policy baltic-patrol-comms",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_comms_status"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioCommsStatus(args);
    }

    private static int RunScenarioCommsStatus(string[] args)
    {
        var policyId = CliArgParser.GetFlag(args, "--policy");
        return ScenarioCommsStatusCommand.Run(policyId, Console.Out);
    }
}
