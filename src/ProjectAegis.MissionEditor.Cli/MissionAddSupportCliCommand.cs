namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_add_support</c>.</summary>
public sealed class MissionAddSupportCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_add_support";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_support --path <scenario.json> --edit-version N --id <id> --role Tanker|AEW|EW [--unit U]+ [--wp lat,lon]+",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_add_support"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionAddSupport(args);
    }

    private static int RunMissionAddSupport(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var missionId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
        {
            Console.Error.WriteLine("mission_add_support requires --path --edit-version --id --role R [--unit U]+ [--wp lat,lon]+");
            return 1;
        }

        try
        {
            var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
            return MissionAddSupportCommand.Run(
                path,
                editVersion,
                missionId,
                CliArgParser.GetRepeated(args, "--unit"),
                CliArgParser.GetFlag(args, "--role") ?? string.Empty,
                zone,
                Console.Out);
        }
        catch (FormatException ex)
        {
            return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
        }
    }
}
