namespace ProjectAegis.MissionEditor.Cli;

using System.Text.Json;
using Data.Scenario.Authoring;

/// <summary>ADR-035 module for CLI command <c>scenario_save</c>.</summary>
public sealed class ScenarioSaveCliCommand : ICliCommand
{
    /// <inheritdoc />
    public string Name => "scenario_save";

    /// <inheritdoc />
    public IReadOnlyList<string> Aliases { get; } = Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyList<string> UsageLines { get; } =
    [
        "  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_save --path <scenario.json> [--out <copy.json>] [--edit-version N]",
    ];

    /// <inheritdoc />
    public IReadOnlyList<string> McpToolNames { get; } = ["scenario_save"];

    /// <inheritdoc />
    public bool AttachValidationAfterMutation => false;

    /// <inheritdoc />
    public bool IsDispatchable => true;

    /// <inheritdoc />
    public int Execute(string[] args)
    {
        return RunScenarioSave(args);
    }

    private static int RunScenarioSave(string[] args)
    {
        var path = CliArgParser.GetFlag(args, "--path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("scenario_save requires --path <scenario.json>");
            return 1;
        }

        if (!File.Exists(path))
        {
            return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
        }

        var dest = CliArgParser.GetFlag(args, "--out") ?? path;
        var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);

        try
        {
            var editor = ScenarioDocumentEditor.Load(path);
            if (editVersion >= 0)
            {
                editor.RequireEditVersion(editVersion, path);
            }

            editor.Save(dest);
            return CliAuthoringMutation.WriteOkWithValidation(Console.Out, dest, new Dictionary<string, object?>
            {
                ["ok"] = true,
                ["path"] = dest,
                ["editVersion"] = editor.Metadata.EditVersion,
                ["fileHash"] = editor.ComputeFileHash(),
            });
        }
        catch (ScenarioEditConflictException ex)
        {
            return McpToolResult.WriteError(
                Console.Out,
                ex.Code,
                ex.Message,
                new { currentEditVersion = ex.CurrentEditVersion, fileHash = ex.FileHash });
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or JsonException or UnauthorizedAccessException)
        {
            return McpToolResult.WriteError(Console.Out, "LOAD_FAILED", ex.Message);
        }
    }

    // AME-8.1: after a successful mutating authoring verb, re-run the Validation Engine
    // and attach current findings without changing the mutation exit code (draft save stays allowed).
}
