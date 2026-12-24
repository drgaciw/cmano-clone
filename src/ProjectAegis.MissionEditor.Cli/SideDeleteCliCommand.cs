namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>side_delete</c>.</summary>
public sealed class SideDeleteCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "side_delete";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- side_delete --path <scenario.json> --edit-version N --id <id>",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["side_delete"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => true;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunSideDelete(args);
    }

    private static int RunSideDelete(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        var sideId = CliArgParser.GetFlag(args, "--id");
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(sideId) || editVersion < 0)
        {
            Console.Error.WriteLine("side_delete requires --path --edit-version --id");
            return 1;
        }

        return SideDeleteCommand.Run(path, editVersion, sideId, Console.Out);
    }
}
