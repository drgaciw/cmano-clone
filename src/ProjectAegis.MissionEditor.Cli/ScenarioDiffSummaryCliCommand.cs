namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_diff_summary</c>.</summary>
public sealed class ScenarioDiffSummaryCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_diff_summary";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_diff_summary --before <a.json> --after <b.json>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_diff_summary"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioDiffSummary(args);
    }

    private static int RunScenarioDiffSummary(string[] args)
    {
        var before = CliArgParser.GetFlag(args, "--before");
        var after = CliArgParser.GetFlag(args, "--after");
        return ScenarioDiffSummaryCommand.Run(before ?? string.Empty, after ?? string.Empty, Console.Out);
    }
}
