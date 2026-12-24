namespace ProjectAegis.MissionEditor.Cli;

using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>scenario_umpire_snapshot</c>.</summary>
public sealed class ScenarioUmpireSnapshotCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_umpire_snapshot";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_umpire_snapshot",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_umpire_snapshot"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioUmpireSnapshot(args);
    }

    private static int RunScenarioUmpireSnapshot(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path") ?? "";
        var editor = string.IsNullOrWhiteSpace(path) || !File.Exists(path) ? ScenarioDocumentEditor.CreateNew() : ScenarioDocumentEditor.Load(path);
        var ws = new AdjudicationWorkspace(editor, "umpire");
        Console.WriteLine("umpire and adjudication workspace (first-class)");
        var before = ws.Snapshot("before");
        editor.AddPatrolMission("cli-ump-inject", new[] { "u1" }, new[] { new ScenarioWaypointDto { Lat = 57.0, Lon = 20.0 } });
        editor.CommitMutation();
        var after = ws.Snapshot("after");
        var diff = ws.ComputeDiff(before, after, "umpire inject unit");
        Console.WriteLine($"before/after diffs for umpire interventions: {diff.DiffSummary} reason=\"{diff.Reason}\"");
        var audit = ws.AuditLog("inject", "exercise control", "umpire");
        Console.WriteLine($"audit logging with reasons: action={audit.Action} reason=\"{audit.Reason}\" role={audit.Role}");
        Console.WriteLine(ws.ApplyRoleGuard("umpire"));
        ws.Freeze(); ws.Step(); ws.Resume();
        Console.WriteLine("freeze, step, inject, and resume controls engaged");
        return 0;
    }
}
