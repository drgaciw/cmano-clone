namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_add_from_template</c>.</summary>
public sealed class MissionAddFromTemplateCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_add_from_template";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_from_template --path <scenario.json> --edit-version N --template tpl-patrol-empty --id <id>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_add_from_template"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionAddFromTemplate(args);
    }

    private static int RunMissionAddFromTemplate(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var templateId = CliArgParser.GetFlag(args, "--template");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(templateId) ||
            string.IsNullOrWhiteSpace(missionId) ||
            editVersion < 0)
        {
            Console.Error.WriteLine("mission_add_from_template requires --path --edit-version --template --id");
            return 1;
        }

        return MissionAddFromTemplateCommand.Run(path, editVersion, templateId, missionId, Console.Out);
    }
}
