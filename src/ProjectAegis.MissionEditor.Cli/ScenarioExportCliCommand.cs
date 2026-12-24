namespace ProjectAegis.MissionEditor.Cli;

using System.Text.Json;
using Data.Scenario.Authoring;
using Data.Validation;

/// <summary>ADR-035 module for CLI command <c>scenario_export</c>.</summary>
public sealed class ScenarioExportCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_export";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_export --path <scenario.json>   // S83-01 polished (cites roadmap-execute-plan-07042026.md + boundary-2026-07-04.md + qa units)",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_export"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioExport(args);
    }

    private static int RunScenarioExport(string[] args)
    {
        string? path = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--path" && i + 1 < args.Length)
            {
                path = args[++i];
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_export requires --path <scenario.json>");
            return 1;
        }

        if (!File.Exists(path))
        {
            return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
        }

        try
        {
            var document = ScenarioDocumentJsonLoader.LoadFromFile(path);
            var catalog = ScenarioValidateCommand.ResolveCatalogPublic(document);
            var config = new ValidationConfig();
            var pkg = ScenarioExportCommand.Prepare(document, catalog, config);

            // S83-01 polish: use new formatter + full package info
            var summary = ScenarioExportCommand.FormatExportSummary(pkg);
            var result = new
            {
                ok = pkg.Allowed,
                path,
                summary,
                transformCount = pkg.TransformManifest.Count,
                validationReportHash = pkg.ValidationReport.ReportHash,
                allowed = pkg.Allowed,
                editVersion = pkg.ExportDocument.Metadata?.EditVersion,
            };
            // Always emit machine-readable JSON; non-zero exit when validation blocks export
            // (parity with scenario_export_brief / scenario_simulate_sample).
            if (!pkg.Allowed)
            {
                Console.Out.WriteLine(JsonSerializer.Serialize(
                    result,
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
                return 1;
            }

            return McpToolResult.WriteOk(Console.Out, result);
        }
        catch (Exception ex)
        {
            return McpToolResult.WriteError(Console.Out, "EXPORT_ERROR", ex.Message);
        }
    }
}
