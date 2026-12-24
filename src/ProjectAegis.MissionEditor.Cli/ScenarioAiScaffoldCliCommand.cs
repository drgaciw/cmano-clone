namespace ProjectAegis.MissionEditor.Cli;

using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>scenario_ai_scaffold</c>.</summary>
public sealed class ScenarioAiScaffoldCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_ai_scaffold";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_ai_scaffold",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_ai_scaffold"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioAiScaffold(args);
    }

    private static int RunScenarioAiScaffold(string[] args)
    {
        var brief = CliArgParser.GetFlag(args, "--brief") ?? "Baltic defensive";
        var editor = ScenarioDocumentEditor.CreateNew();
        Console.WriteLine(editor.RedTeamPlanningAssistant(brief));
        Console.WriteLine(editor.NlScaffold(brief));
        Console.WriteLine(editor.RunSmokeTestAgent());
        Console.WriteLine(editor.ExplainProvenance("mission-1"));
        Console.WriteLine(editor.BuildManifest("Baltic Defense", brief, editor.Metadata.DbRef ?? "baltic"));
        return 0;
    }
}
