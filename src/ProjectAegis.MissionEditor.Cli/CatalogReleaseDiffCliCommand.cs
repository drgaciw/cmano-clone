namespace ProjectAegis.MissionEditor.Cli;

/// <summary>ADR-035 module for CLI command <c>catalog_release_diff</c>.</summary>
public sealed class CatalogReleaseDiffCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "catalog_release_diff";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_release_diff --db <catalog.db> --from <releaseVersion> --to <releaseVersion>",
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
        return RunCatalogReleaseDiff(args);
    }

    private static int RunCatalogReleaseDiff(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
        {
            CatalogReleaseDiffCommand.PrintHelp(Console.Out);
            return 0;
        }

        var db = CliArgParser.GetFlag(args, "--db");
        var from = CliArgParser.GetFlag(args, "--from");
        var to = CliArgParser.GetFlag(args, "--to");
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            // "--db" takes a value, so it must be excluded (flag AND value) from the positional
            // fallback below, or the db path itself gets misread as <fromReleaseVersion>.
            var positional = CliArgParser.GetPositional(args, "--db");
            if (positional.Count >= 2)
            {
                from ??= positional[0];
                to ??= positional[1];
            }
        }

        if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            Console.Error.WriteLine("catalog_release_diff requires --db --from --to");
            CatalogReleaseDiffCommand.PrintHelp(Console.Error);
            return 1;
        }

        try
        {
            return CatalogReleaseDiffCommand.Run(db, from, to, Console.Out);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
