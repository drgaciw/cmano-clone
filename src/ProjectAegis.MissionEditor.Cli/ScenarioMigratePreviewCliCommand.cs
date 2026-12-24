namespace ProjectAegis.MissionEditor.Cli;

using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>scenario_migrate_preview</c>.</summary>
public sealed class ScenarioMigratePreviewCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_migrate_preview";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_migrate_preview",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_migrate_preview"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioMigratePreview(args);
    }

    private static int RunScenarioMigratePreview(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path") ?? "";
        var target = CliArgParser.GetFlag(args, "--target") ?? "next-db";
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            // headless: use representative with legacy unit (no __verif literal)
            var editor = ScenarioDocumentEditor.CreateNew();
            var pre = editor.ComputeFileHash();
            var (snapId, _) = editor.CreateSnapshotForRollback("pre");
            editor.AddPatrolMission("patrol-legacy-rep", new[] { "legacy-patrol-ship" }, new[] { new ScenarioWaypointDto { Lat = 57.0, Lon = 20.0 } });
            var mid = editor.ComputeFileHash();
            Console.WriteLine(editor.ComparePrePost(pre, mid)); // delta=1 after mutation
            var preview = editor.PreviewDbMigration(target);
            Console.WriteLine(preview);
            // demo real rollback + delta using actual hash (post rollback delta=0)
            editor.RollbackToSnapshot(snapId);
            var post = editor.ComputeFileHash();
            Console.WriteLine(editor.ComparePrePost(pre, post));
            return 0;
        }
        var ed = ScenarioDocumentEditor.Load(path);
        var preHash = ed.ComputeFileHash();
        var (snapId2, _) = ed.CreateSnapshotForRollback("pre-migration");
        Console.WriteLine(ed.PreviewDbMigration(target));
        // rollback demo with real id
        ed.RollbackToSnapshot(snapId2);
        var postHash = ed.ComputeFileHash();
        Console.WriteLine(ed.ComparePrePost(preHash, postHash));
        return 0;
    }
}
