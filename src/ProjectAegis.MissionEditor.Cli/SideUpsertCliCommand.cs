namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>side_upsert</c>.</summary>
public sealed class SideUpsertCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "side_upsert";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- side_upsert --path <scenario.json> --edit-version N --id <id> --name <name> [--roe ROE] [--emcon EMCON] [--posture P]*",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["side_upsert"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunSideUpsert(args);
    }

    private static int RunSideUpsert(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var sideId = CliArgParser.GetFlag(args, "--id");
        var name = CliArgParser.GetFlag(args, "--name");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(sideId) ||
            string.IsNullOrWhiteSpace(name) ||
            editVersion < 0)
        {
            Console.Error.WriteLine(
                "side_upsert requires --path --edit-version --id --name [--roe ROE] [--emcon EMCON] [--posture P]*");
            return 1;
        }

        return SideUpsertCommand.Run(
            path,
            editVersion,
            sideId,
            name,
            CliArgParser.GetFlag(args, "--roe"),
            CliArgParser.GetFlag(args, "--emcon"),
            CliArgParser.GetRepeated(args, "--posture"),
            Console.Out);
    }
}
