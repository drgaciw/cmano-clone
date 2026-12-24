namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_cyber_status</c>.</summary>
public sealed class ScenarioCyberStatusCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_cyber_status";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_cyber_status --policy baltic-patrol-comms",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_cyber_status"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioCyberStatus(args);
    }

    private static int RunScenarioCyberStatus(string[] args)
    {
        var policyId = CliArgParser.GetFlag(args, "--policy");
        return ScenarioCyberStatusCommand.Run(policyId, Console.Out);
    }
}
