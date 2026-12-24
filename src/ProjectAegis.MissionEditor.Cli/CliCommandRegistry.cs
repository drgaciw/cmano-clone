using System.Reflection;

namespace ProjectAegis.MissionEditor.Cli;

/// <summary>
/// ADR-035 command registry keyed by command name. Iteration is ordinal by
/// primary name so generated usage and MCP name lists stay deterministic.
/// </summary>
public sealed class CliCommandRegistry
{
    private readonly Dictionary<string, ICliCommand> _byName = new(StringComparer.Ordinal);
    private readonly List<ICliCommand> _commands = [];

    /// <summary>Registered commands in ordinal primary-name order.</summary>
    public IReadOnlyList<ICliCommand> Commands =>
        _commands.OrderBy(c => c.Name, StringComparer.Ordinal).ToArray();

    /// <summary>MCP tool names declared by registered commands, ordinal order.</summary>
    public IReadOnlyList<string> McpToolNames =>
        Commands
            .SelectMany(c => c.McpToolNames)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Discovers every concrete <see cref="ICliCommand"/> in the CLI assembly and
    /// registers it. Duplicate names or aliases fail closed.
    /// </summary>
    public static CliCommandRegistry Discover() => Discover(typeof(CliCommandRegistry).Assembly);

    /// <summary>Discovers command modules from <paramref name="assembly"/>.</summary>
    public static CliCommandRegistry Discover(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var registry = new CliCommandRegistry();
        var types = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ICliCommand).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
        foreach (var type in types)
        {
            if (Activator.CreateInstance(type) is not ICliCommand command)
            {
                throw new InvalidOperationException($"Could not construct CLI command type '{type.FullName}'.");
            }

            registry.Register(command);
        }

        return registry;
    }

    /// <summary>Registers <paramref name="command"/>. Duplicate names or aliases throw.</summary>
    public void Register(ICliCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.Name))
        {
            throw new InvalidOperationException("CLI command name must be non-empty.");
        }

        AddKey(command.Name, command);
        foreach (var alias in command.Aliases)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                throw new InvalidOperationException($"CLI command '{command.Name}' has an empty alias.");
            }

            AddKey(alias, command);
        }

        _commands.Add(command);
    }

    /// <summary>Looks up a command by primary name or alias.</summary>
    public bool TryGet(string name, out ICliCommand? command)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            command = null;
            return false;
        }

        return _byName.TryGetValue(name, out command);
    }

    /// <summary>Builds deterministic usage text from registered dispatchable commands.</summary>
    public string FormatUsage()
    {
        var lines = new List<string>
        {
            "Project Aegis — Mission Editor headless MCP tools",
            "Usage:",
        };
        foreach (var command in Commands.Where(c => c.IsDispatchable))
        {
            if (command.UsageLines.Count == 0)
            {
                lines.Add("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- " + command.Name);
                continue;
            }

            foreach (var usage in command.UsageLines)
            {
                lines.Add(usage.StartsWith("  ", StringComparison.Ordinal) ? usage : "  " + usage);
            }
        }

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    /// <summary>Writes <see cref="FormatUsage"/> to <paramref name="output"/>.</summary>
    public void PrintUsage(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.Write(FormatUsage());
    }

    private void AddKey(string key, ICliCommand command)
    {
        if (_byName.TryGetValue(key, out var existing))
        {
            throw new InvalidOperationException(
                $"Duplicate CLI command '{key}' registered by '{command.Name}' and '{existing.Name}'.");
        }

        _byName[key] = command;
    }
}
