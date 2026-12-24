namespace ProjectAegis.MissionEditor.Cli;

using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>scenario_load</c>.</summary>
public sealed class ScenarioLoadCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_load";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_load --path <scenario.json>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_load"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioLoad(args);
    }

    private static int RunScenarioLoad(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_load requires --path <scenario.json>");
            return 1;
        }

        if (!File.Exists(path))
        {
            return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
        }

        if (!ScenarioLoadGuard.TryLoad(path, Console.Out, out var document, out var loadExit))
        {
            return loadExit;
        }

        var editor = ScenarioDocumentEditor.Load(path);
        return CliAuthoringMutation.WriteOkWithValidation(Console.Out, path, new Dictionary<string, object?>
        {
            ["ok"] = true,
            ["path"] = path,
            ["editVersion"] = document.Metadata.EditVersion,
            ["fileHash"] = editor.ComputeFileHash(),
            ["missionCount"] = document.Missions.Count,
            ["eventCount"] = document.Events is null ? 0 : document.Events.Count,
            ["sideCount"] = document.Sides.Count,
        });
    }
}
