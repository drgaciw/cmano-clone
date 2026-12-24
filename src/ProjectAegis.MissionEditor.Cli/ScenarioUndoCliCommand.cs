namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_undo</c>.</summary>
public sealed class ScenarioUndoCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_undo";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_undo --path <scenario.json> --edit-version N",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_undo"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioUndo(args);
    }

    private static int RunScenarioUndo(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || editVersion < 0)
        {
            Console.Error.WriteLine("scenario_undo requires --path --edit-version");
            return 1;
        }

        return ScenarioUndoCommand.Run(path, editVersion, Console.Out);
    }
}
