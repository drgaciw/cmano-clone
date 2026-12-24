namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_near_future_spawn</c>.</summary>
public sealed class ScenarioNearFutureSpawnCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_near_future_spawn";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_near_future_spawn --path <scenario.json>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_near_future_spawn"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioNearFutureSpawn(args);
    }

    private static int RunScenarioNearFutureSpawn(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_near_future_spawn requires --path <scenario.json>");
            return 1;
        }

        return ScenarioNearFutureSpawnCommand.Run(path, Console.Out);
    }
}
