namespace ProjectAegis.MissionEditor.Cli;

/// <summary>
/// ADR-035 dispatcher: empty args and unknown commands keep the historical
/// usage / exit-code contract; known names run the registered module.
/// </summary>
public static class CliCommandDispatcher
{
    private static readonly Lazy<CliCommandRegistry> DefaultRegistry = new(CliCommandRegistry.Discover);

    /// <summary>Dispatches <paramref name="args"/> using the discovered registry.</summary>
    public static int Run(string[] args) => Run(args, DefaultRegistry.Value);

    /// <summary>Dispatches <paramref name="args"/> using <paramref name="registry"/>.</summary>
    public static int Run(string[] args, CliCommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(registry);

        if (args.Length == 0)
        {
            registry.PrintUsage(Console.Out);
            return 1;
        }

        var commandName = args[0];
        if (!registry.TryGet(commandName, out var command) || command is null || !command.IsDispatchable)
        {
            Console.Error.WriteLine($"Unknown command: {commandName}");
            registry.PrintUsage(Console.Out);
            return 1;
        }

        var rest = args.Skip(1).ToArray();
        if (command.AttachValidationAfterMutation)
        {
            var path = command.Name == "scenario_create"
                ? CliArgParser.GetFlag(rest, "--out")
                : CliAuthoringMutation.MutationPath(rest);
            return CliAuthoringMutation.Run(() => command.Execute(rest), path);
        }

        return command.Execute(rest);
    }
}
