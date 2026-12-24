namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_create</c>.</summary>
public sealed class ScenarioCreateCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_create";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_create --out <scenario.json> [--db-ref R] [--policy-id P] [--seed N]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_create"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioCreate(args);
    }

    private static int RunScenarioCreate(string[] args)
    {
        var outPath = CliArgParser.GetFlag(args, "--out");
        if (string.IsNullOrWhiteSpace(outPath))
        {
            Console.Error.WriteLine("scenario_create requires --out <scenario.json>");
            return 1;
        }

        return ScenarioCreateCommand.Run(
            outPath,
            CliArgParser.GetFlag(args, "--db-ref"),
            CliArgParser.GetFlag(args, "--policy-id"),
            CliArgParser.GetULongFlag(args, "--seed"),
            Console.Out);
    }
}
