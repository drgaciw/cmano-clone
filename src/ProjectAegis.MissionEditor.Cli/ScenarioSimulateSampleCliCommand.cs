namespace ProjectAegis.MissionEditor.Cli;

using Sim.Scenario;

/// <summary>ADR-035 module for CLI command <c>scenario_simulate_sample</c>.</summary>
public sealed class ScenarioSimulateSampleCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_simulate_sample";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_simulate_sample --path <scenario.json> [--ticks N]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_simulate_sample"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunSimulateSample(args);
    }

    private static int RunSimulateSample(string[] args)
    {
        string? path = null;
        string? policyDir = null;
        var ticks = 32;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--path" && i + 1 < args.Length)
            {
                path = args[++i];
            }
            else if (args[i] == "--ticks" && i + 1 < args.Length && int.TryParse(args[++i], out var t))
            {
                ticks = Math.Max(1, t);
            }
            else if (args[i] == "--policy-dir" && i + 1 < args.Length)
            {
                policyDir = args[++i];
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_simulate_sample requires --path <scenario.json>");
            return 1;
        }

        if (policyDir != null)
        {
            ScenarioPolicyRepository.LoadFromDirectory(policyDir);
        }

        return ScenarioSimulateSampleCommand.Run(path, ticks, quiet: false, Console.Out);
    }
}
