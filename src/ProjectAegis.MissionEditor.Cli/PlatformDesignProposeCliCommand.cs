namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>platform_design_propose</c>.</summary>
public sealed class PlatformDesignProposeCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "platform_design_propose";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_design_propose",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["platform_design_propose"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return PlatformDesignProposeCommand.Run(args, Console.Out);
    }
}
