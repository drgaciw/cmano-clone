namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_publish</c>.</summary>
public sealed class ScenarioPublishCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_publish";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_publish --path <scenario.json>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_publish"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioPublish(args);
    }

    private static int RunScenarioPublish(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_publish requires --path <scenario.json>");
            return 1;
        }

        return ScenarioPublishCommand.Run(path, Console.Out);
    }
}
