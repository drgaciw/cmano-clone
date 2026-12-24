namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>mission_plan_suggest</c>.</summary>
public sealed class MissionPlanSuggestCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "mission_plan_suggest";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest --intent \"patrol and strike baltic\"",
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest --intent \"Blue patrol u1\" --provider fake --fixture valid-draft  (DRG-747; fake only; proposal+diff; no apply)",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["mission_plan_suggest"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunMissionPlanSuggest(args);
    }

    private static int RunMissionPlanSuggest(string[] args)
    {
        var intent = CliArgParser.GetFlag(args, "--intent");
        if (string.IsNullOrWhiteSpace(intent))
        {
            Console.Error.WriteLine("mission_plan_suggest requires --intent <text>");
            return 1;
        }

        // DRG-747: opt-in --provider fake; keyword path remains default (byte-identical).
        if (!HasProviderSwitch(args))
        {
            return MissionPlanSuggestCommand.Run(intent, Console.Out);
        }

        var providerValue = GetOptionalFlagValue(args, "--provider") ?? "fake";
        if (!string.Equals(providerValue, "fake", StringComparison.OrdinalIgnoreCase))
        {
            return McpToolResult.WriteError(
                Console.Out,
                "PROVIDER_NOT_CONFIGURED",
                "Only --provider fake is supported in this slice; live providers/model/budget remain owner-TBD.");
        }

        var expectedRaw = CliArgParser.GetFlag(args, "--expected-edit-version");
        var currentRaw = CliArgParser.GetFlag(args, "--current-edit-version");
        int? expected = int.TryParse(expectedRaw, out var e) ? e : null;
        int? current = int.TryParse(currentRaw, out var c) ? c : null;

        return MissionPlanSuggestCommand.RunProviderFake(
            intent: intent,
            fixtureCaseId: CliArgParser.GetFlag(args, "--fixture"),
            scriptPath: CliArgParser.GetFlag(args, "--script"),
            expectedEditVersion: expected,
            currentEditVersion: current,
            allowedUnitIds: CliArgParser.GetRepeated(args, "--allowed-unit"),
            allowedTargetIds: CliArgParser.GetRepeated(args, "--allowed-target"),
            supportedMissionTypes: CliArgParser.GetRepeated(args, "--supported-mission-type"),
            idempotencyKey: CliArgParser.GetFlag(args, "--idempotency-key"),
            dbRef: CliArgParser.GetFlag(args, "--db-ref"),
            output: Console.Out);
    }

    private static bool HasProviderSwitch(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--provider", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    // Reads an optional value after a switch when the next token is not another flag.

    private static string? GetOptionalFlagValue(string[] args, string name)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], name, StringComparison.Ordinal))
            {
                continue;
            }

            if (i + 1 < args.Length && !args[i + 1].StartsWith('-'))
            {
                return args[i + 1];
            }

            return null;
        }

        return null;
    }
}
