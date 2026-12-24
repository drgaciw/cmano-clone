using System.Diagnostics;
using System.Text.Json;
using NUnit.Framework;
using ProjectAegis.Data.Scenario.Authoring;

namespace ProjectAegis.MissionEditor.Cli.Tests;

/// <summary>
/// DRG-274 / AUTH-01 / AME-8.1: headless CLI/MCP verbs <c>event_validate</c>,
/// <c>scenario_load</c>, <c>scenario_save</c>, and post-mutation validation findings.
/// </summary>
[TestFixture]
public sealed class Ame81CliMcpValidationGapTests
{
    [Test]
    public void mcp_manifest_lists_event_validate_scenario_load_and_scenario_save()
    {
        var path = ResolveManifestPath();
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var names = doc.RootElement.GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString())
            .Where(n => n != null)
            .ToHashSet(StringComparer.Ordinal);

        Assert.That(names, Does.Contain("event_validate"));
        Assert.That(names, Does.Contain("scenario_load"));
        Assert.That(names, Does.Contain("scenario_save"));

        foreach (var verb in new[] { "event_validate", "scenario_load", "scenario_save" })
        {
            var tool = doc.RootElement.GetProperty("tools").EnumerateArray()
                .Single(t => t.GetProperty("name").GetString() == verb);
            Assert.That(tool.TryGetProperty("inputSchema", out _), Is.True, $"{verb} missing inputSchema");
        }
    }

    [Test]
    public void event_validate_cli_is_wired_and_returns_debugger_projection()
    {
        var path = CreateTempScenario();
        try
        {
            Assert.That(
                EventAddCommand.Run(
                    path,
                    editVersion: 1,
                    eventId: "evt-ame81",
                    triggerType: "Time",
                    Array.Empty<ScenarioEventConditionDto>(),
                    Array.Empty<ScenarioEventActionDto>(),
                    new StringWriter()),
                Is.EqualTo(0));

            var (exit, stdout, stderr) = RunCli("event_validate", "--path", path, "--id", "evt-ame81");
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            Assert.That(doc.RootElement.GetProperty("event_id").GetString(), Is.EqualTo("evt-ame81"));
            Assert.That(doc.RootElement.TryGetProperty("fired", out _), Is.True);
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void event_validate_missing_event_returns_event_not_found()
    {
        var path = CreateTempScenario();
        try
        {
            var (exit, stdout, stderr) = RunCli("event_validate", "--path", path, "--id", "missing-evt");
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(1), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            Assert.That(doc.RootElement.GetProperty("ok").GetBoolean(), Is.False);
            Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("EVENT_NOT_FOUND"));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void event_validate_missing_file_returns_not_found()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"aegis-ame81-missing-{Guid.NewGuid():N}.json");
        var (exit, stdout, stderr) = RunCli("event_validate", "--path", missing, "--id", "evt");
        Assert.That(stderr, Does.Not.Contain("Unknown command"));
        Assert.That(exit, Is.EqualTo(1), stderr + stdout);
        using var doc = JsonDocument.Parse(stdout);
        Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("NOT_FOUND"));
    }

    [Test]
    public void scenario_load_cli_returns_canonical_summary_and_validation_findings()
    {
        var path = CreateTempScenario();
        try
        {
            var before = File.ReadAllBytes(path);
            var (exit, stdout, stderr) = RunCli("scenario_load", "--path", path);
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            var root = doc.RootElement;
            Assert.That(root.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(root.GetProperty("path").GetString(), Is.EqualTo(path));
            Assert.That(root.GetProperty("editVersion").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("fileHash").GetString(), Is.Not.Empty);
            Assert.That(root.TryGetProperty("validation", out var validation), Is.True);
            Assert.That(validation.TryGetProperty("reportHash", out var hash), Is.True);
            Assert.That(hash.GetString(), Is.Not.Empty);
            Assert.That(validation.TryGetProperty("findings", out _), Is.True);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before), "scenario_load must not mutate the canonical file");
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void scenario_load_missing_file_returns_not_found()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"aegis-ame81-load-missing-{Guid.NewGuid():N}.json");
        var (exit, stdout, stderr) = RunCli("scenario_load", "--path", missing);
        Assert.That(stderr, Does.Not.Contain("Unknown command"));
        Assert.That(exit, Is.EqualTo(1), stderr + stdout);
        using var doc = JsonDocument.Parse(stdout);
        Assert.That(doc.RootElement.GetProperty("ok").GetBoolean(), Is.False);
        Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("NOT_FOUND"));
    }

    [Test]
    public void scenario_load_malformed_json_returns_load_failed()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-ame81-bad-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{bad json");
        try
        {
            var (exit, stdout, stderr) = RunCli("scenario_load", "--path", path);
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(1), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("LOAD_FAILED"));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void scenario_save_cli_rewrites_canonical_file_without_bumping_edit_version_and_returns_validation()
    {
        var path = CreateTempScenario();
        try
        {
            var (exit, stdout, stderr) = RunCli("scenario_save", "--path", path, "--edit-version", "1");
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            var root = doc.RootElement;
            Assert.That(root.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(root.GetProperty("editVersion").GetInt32(), Is.EqualTo(1));
            Assert.That(root.TryGetProperty("validation", out var validation), Is.True);
            Assert.That(validation.GetProperty("reportHash").GetString(), Is.Not.Empty);
            Assert.That(ScenarioDocumentJsonLoader.LoadFromFile(path).Metadata.EditVersion, Is.EqualTo(1));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void scenario_save_stale_edit_version_returns_conflict_and_leaves_file_unchanged()
    {
        var path = CreateTempScenario();
        try
        {
            var before = File.ReadAllBytes(path);
            var (exit, stdout, stderr) = RunCli("scenario_save", "--path", path, "--edit-version", "99");
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(3), stderr + stdout);
            using var doc = JsonDocument.Parse(stdout);
            Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("CONFLICT"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void scenario_save_out_path_writes_copy_and_returns_validation()
    {
        var path = CreateTempScenario();
        var copy = Path.Combine(Path.GetTempPath(), $"aegis-ame81-save-copy-{Guid.NewGuid():N}.json");
        try
        {
            var (exit, stdout, stderr) = RunCli("scenario_save", "--path", path, "--out", copy);
            Assert.That(stderr, Does.Not.Contain("Unknown command"));
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            Assert.That(File.Exists(copy), Is.True);
            using var doc = JsonDocument.Parse(stdout);
            Assert.That(doc.RootElement.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(doc.RootElement.GetProperty("path").GetString(), Is.EqualTo(copy));
            Assert.That(doc.RootElement.TryGetProperty("validation", out _), Is.True);
        }
        finally
        {
            DeleteQuiet(path);
            DeleteQuiet(copy);
        }
    }

    [Test]
    public void mutating_event_add_cli_reruns_validation_and_returns_findings()
    {
        var path = CreateTempScenario();
        try
        {
            var (exit, stdout, stderr) = RunCli(
                "event_add",
                "--path", path,
                "--edit-version", "1",
                "--id", "evt-post",
                "--trigger", "Time");
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var doc = JsonDocument.Parse(ExtractFirstJsonObject(stdout));
            var root = doc.RootElement;
            Assert.That(root.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(root.TryGetProperty("validation", out var validation), Is.True, stdout);
            Assert.That(validation.GetProperty("reportHash").GetString(), Is.Not.Empty);
            Assert.That(validation.TryGetProperty("findings", out _), Is.True);
            Assert.That(ScenarioDocumentJsonLoader.LoadFromFile(path).Events!, Has.Exactly(1).Items);
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void mutating_mission_add_patrol_cli_reruns_validation_deterministically()
    {
        var path = CreateTempScenario();
        try
        {
            var (exit, stdout, stderr) = RunCli(
                "mission_add_patrol",
                "--path", path,
                "--edit-version", "1",
                "--id", "patrol-ame81",
                "--unit", "u1",
                "--wp", "57,20",
                "--wp", "57.1,20.1",
                "--wp", "57.2,20.2");
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var first = JsonDocument.Parse(ExtractFirstJsonObject(stdout));
            Assert.That(first.RootElement.TryGetProperty("validation", out var validation), Is.True, stdout);
            var hash = validation.GetProperty("reportHash").GetString();
            Assert.That(hash, Is.Not.Empty);

            using var validateWriter = new StringWriter();
            ScenarioValidateCommand.Run(path, quiet: false, validateWriter);
            using var report = JsonDocument.Parse(validateWriter.ToString());
            Assert.That(report.RootElement.GetProperty("reportHash").GetString(), Is.EqualTo(hash));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void mutating_scenario_create_cli_reruns_validation_and_returns_findings()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-ame81-create-{Guid.NewGuid():N}.json");
        try
        {
            var (exit, stdout, stderr) = RunCli(
                "scenario_create",
                "--out", path,
                "--db-ref", "baltic_patrol",
                "--policy-id", "baltic-patrol-catalog",
                "--seed", "42");
            Assert.That(exit, Is.EqualTo(0), stderr + stdout);
            using var doc = JsonDocument.Parse(ExtractFirstJsonObject(stdout));
            Assert.That(doc.RootElement.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(doc.RootElement.TryGetProperty("validation", out var validation), Is.True, stdout);
            Assert.That(validation.GetProperty("reportHash").GetString(), Is.Not.Empty);
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    [Test]
    public void failed_mutation_does_not_rewrite_stdout_as_success_validation()
    {
        var path = CreateTempScenario();
        try
        {
            var (exit, stdout, stderr) = RunCli(
                "event_add",
                "--path", path,
                "--edit-version", "99",
                "--id", "stale",
                "--trigger", "Time");
            Assert.That(exit, Is.EqualTo(3), stderr + stdout);
            using var doc = JsonDocument.Parse(ExtractFirstJsonObject(stdout));
            Assert.That(doc.RootElement.GetProperty("ok").GetBoolean(), Is.False);
            Assert.That(doc.RootElement.GetProperty("code").GetString(), Is.EqualTo("CONFLICT"));
        }
        finally
        {
            DeleteQuiet(path);
        }
    }

    private static string CreateTempScenario()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-ame81-{Guid.NewGuid():N}.json");
        ScenarioDocumentEditor.CreateNew().Save(path);
        return path;
    }

    private static void DeleteQuiet(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static (int ExitCode, string Stdout, string Stderr) RunCli(params string[] args)
    {
        var cliDllPath = Path.Combine(AppContext.BaseDirectory, "ProjectAegis.MissionEditor.Cli.dll");
        Assert.That(File.Exists(cliDllPath), Is.True, $"Expected built CLI at {cliDllPath}");

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(cliDllPath);
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start dotnet");
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(60_000);
        return (proc.ExitCode, stdout, stderr);
    }

    /// <summary>
    /// Mutation JSON may be compact one-liners; validation reports are indented.
    /// After GREEN, mutation envelopes include a nested validation object so the
    /// whole stdout is one JSON value. This helper still accepts a leading object.
    /// </summary>
    private static string ExtractFirstJsonObject(string stdout)
    {
        var trimmed = stdout.Trim();
        if (trimmed.StartsWith('{'))
        {
            return trimmed;
        }

        throw new InvalidOperationException("CLI stdout was not a JSON object: " + stdout);
    }

    private static string ResolveManifestPath()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8; i++)
        {
            var candidate = Path.Combine(dir, "tools", "mission-editor", "mcp-tools.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = Path.GetDirectoryName(dir) ?? dir;
        }

        dir = Directory.GetCurrentDirectory();
        for (var i = 0; i < 8; i++)
        {
            var candidate = Path.Combine(dir, "tools", "mission-editor", "mcp-tools.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = Path.GetDirectoryName(dir) ?? dir;
        }

        throw new FileNotFoundException("mcp-tools.json");
    }
}
