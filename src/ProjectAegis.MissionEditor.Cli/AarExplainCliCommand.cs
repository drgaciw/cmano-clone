namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>aar_explain</c>.</summary>
public sealed class AarExplainCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "aar_explain";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- aar_explain --evidence <evidence.jsonl> [--enabled true] [--artifact-root DIR] [--script draft.json]  (opt-in; fake client; exit 0=structured result incl. failure statuses, 1=usage/IO)",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["aar_explain"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunAarExplain(args);
    }

    private static int RunAarExplain(string[] args)
    {
        var evidence = CliArgParser.GetFlag(args, "--evidence");
        var enabledRaw = CliArgParser.GetFlag(args, "--enabled");
        var enabled = string.Equals(enabledRaw, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(enabledRaw, "1", StringComparison.OrdinalIgnoreCase);
        var artifactRoot = CliArgParser.GetFlag(args, "--artifact-root");
        var script = CliArgParser.GetFlag(args, "--script");
        return AarExplainCommand.RunAsync(evidence, enabled, artifactRoot, script, Console.Out)
            .GetAwaiter()
            .GetResult();
    }
}
