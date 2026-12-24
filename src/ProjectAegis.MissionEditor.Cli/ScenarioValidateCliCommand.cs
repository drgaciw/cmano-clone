namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>scenario_validate</c>.</summary>
public sealed class ScenarioValidateCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_validate";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_validate --path <scenario.json>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_validate"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioValidate(args);
    }

    private static int RunScenarioValidate(string[] args)
    {
        string? path = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--path" && i + 1 < args.Length)
            {
                path = args[++i];
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_validate requires --path <scenario.json>");
            return 1;
        }

        return ScenarioValidateCommand.Run(path, quiet: false, Console.Out);
    }
}
