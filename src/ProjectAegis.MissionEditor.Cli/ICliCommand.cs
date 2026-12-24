namespace ProjectAegis.MissionEditor.Cli;

/// <summary>
/// One Mission Editor CLI / MCP command module (ADR-035). Implementations are
/// discovered by <see cref="CliCommandRegistry.Discover()"/> so a new command does
/// not require a <c>Program.cs</c> switch case.
/// </summary>
public interface ICliCommand
{
    /// <summary>Primary command name used on the CLI and as the registry key.</summary>
    string Name { get; }

    /// <summary>Additional names that dispatch to this command (for example <c>event_update</c>).</summary>
    IReadOnlyList<string> Aliases { get; }

    /// <summary>Usage lines printed by generated help, without the leading indent.</summary>
    IReadOnlyList<string> UsageLines { get; }

    /// <summary>
    /// MCP tool names published in <c>mcp-tools.json</c> for this module.
    /// Empty when the command is CLI-only.
    /// </summary>
    IReadOnlyList<string> McpToolNames { get; }

    /// <summary>
    /// When true, a successful mutation re-runs the Validation Engine and attaches
    /// findings (AME-8.1) without changing the mutation exit code.
    /// </summary>
    bool AttachValidationAfterMutation { get; }

    /// <summary>
    /// False for MCP-only manifest entries that are not CLI verbs (S21 OSINT tools).
    /// </summary>
    bool IsDispatchable { get; }

    /// <summary>Runs the command with arguments after the command name.</summary>
    /// <returns>Process exit code.</returns>
    int Execute(string[] args);
}
