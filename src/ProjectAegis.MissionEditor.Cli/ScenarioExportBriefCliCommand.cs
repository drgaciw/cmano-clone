namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_export_brief</c>.</summary>
public sealed class ScenarioExportBriefCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_export_brief";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_export_brief --path <scenario.json> [--out brief.md]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_export_brief"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunExportBrief(args);
    }

    private static int RunExportBrief(string[] args)
    {
        string? path = null;
        string? outPath = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--path" && i + 1 < args.Length)
            {
                path = args[++i];
            }
            else if (args[i] == "--out" && i + 1 < args.Length)
            {
                outPath = args[++i];
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_export_brief requires --path <scenario.json>");
            return 1;
        }

        var exit = ScenarioValidateCommand.Run(path, quiet: true, Console.Out);
        if (exit != 0)
        {
            Console.Error.WriteLine("Export blocked: validation failed.");
            return exit;
        }

        outPath ??= Path.ChangeExtension(path, ".brief.md");
        File.WriteAllText(outPath, $"# Scenario brief\n\nSource: `{path}`\n\n_Validation passed; briefing content is P1._\n");
        Console.WriteLine($"BRIEF_WRITTEN={outPath}");
        return 0;
    }

    // scenario_export --path: S83-01 polished export surface. Loads and prepares via ScenarioExportCommand,
    // then emits a JSON summary. Completes the track D command surface; see sprint-83-export-undo-ferry.md,
    // roadmap-execute-plan-07042026.md, scenario-editor-scope-boundary-2026-07-04.md, and QA plans 5/13/14.
}
