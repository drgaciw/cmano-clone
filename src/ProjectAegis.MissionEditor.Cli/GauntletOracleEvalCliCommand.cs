namespace ProjectAegis.MissionEditor.Cli;

using Data.Catalog;

/// <summary>ADR-035 module for CLI command <c>gauntlet_oracle_eval</c>.</summary>
public sealed class GauntletOracleEvalCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "gauntlet_oracle_eval";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- gauntlet_oracle_eval --policy <path.json> --csv <path.csv> [--out <oracle-eval.json>]",
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- gauntlet_oracle_eval --policy-dir <dir> --csv <path.csv> [--out <oracle-eval.json>]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunGauntletOracleEval(args);
    }

    private static int RunGauntletOracleEval(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
        {
            GauntletOracleEvalCommand.PrintHelp(Console.Out);
            return 0;
        }

        var policy = CliArgParser.GetFlag(args, "--policy");
        var policyDir = CliArgParser.GetFlag(args, "--policy-dir");
        var csv = CliArgParser.GetFlag(args, "--csv");
        var outPath = CliArgParser.GetFlag(args, "--out");
        var profile = CliArgParser.GetFlag(args, "--profile")
                      ?? GauntletOracleEvaluator.ProfileLadder;
        return GauntletOracleEvalCommand.Run(policy, policyDir, csv, outPath, Console.Out, profile);
    }
}
