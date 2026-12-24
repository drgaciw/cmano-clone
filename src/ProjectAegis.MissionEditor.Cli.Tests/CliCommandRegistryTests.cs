namespace ProjectAegis.MissionEditor.Cli.Tests;

using System.Diagnostics;
using System.Text.Json;
using Cli;
using NUnit.Framework;

/// <summary>
/// ADR-035 Stage 2: self-registering CLI command registry discovery, duplicate
/// guard, usage generation, MCP manifest parity, and dispatch behavior.
/// </summary>
[TestFixture]
public sealed class CliCommandRegistryTests
{
    [Test]
    public void discover_registers_every_current_program_switch_command()
    {
        var registry = CliCommandRegistry.Discover();
        foreach (var name in ExpectedDispatchNames)
        {
            Assert.That(registry.TryGet(name, out var command), Is.True, $"missing command '{name}'");
            Assert.That(command!.IsDispatchable, Is.True, name);
        }
    }

    [Test]
    public void discover_registers_event_update_as_alias_of_event_add()
    {
        var registry = CliCommandRegistry.Discover();
        Assert.That(registry.TryGet("event_add", out var add), Is.True);
        Assert.That(registry.TryGet("event_update", out var update), Is.True);
        Assert.That(update, Is.SameAs(add));
    }

    [Test]
    public void register_duplicate_command_name_throws()
    {
        var registry = new CliCommandRegistry();
        registry.Register(new StubCliCommand("dup_cmd"));
        var ex = Assert.Throws<InvalidOperationException>(() => registry.Register(new StubCliCommand("dup_cmd")));
        Assert.That(ex!.Message, Does.Contain("dup_cmd"));
    }

    [Test]
    public void register_duplicate_alias_throws()
    {
        var registry = new CliCommandRegistry();
        registry.Register(new StubCliCommand("primary", aliases: ["shared_alias"]));
        var ex = Assert.Throws<InvalidOperationException>(
            () => registry.Register(new StubCliCommand("other", aliases: ["shared_alias"])));
        Assert.That(ex!.Message, Does.Contain("shared_alias"));
    }

    [Test]
    public void commands_iterate_in_ordinal_name_order()
    {
        var registry = new CliCommandRegistry();
        registry.Register(new StubCliCommand("zeta"));
        registry.Register(new StubCliCommand("alpha"));
        registry.Register(new StubCliCommand("mu"));
        Assert.That(registry.Commands.Select(c => c.Name), Is.EqualTo(new[] { "alpha", "mu", "zeta" }));
    }

    [Test]
    public void format_usage_lists_every_dispatchable_command_in_ordinal_order()
    {
        var registry = CliCommandRegistry.Discover();
        var usage = registry.FormatUsage();
        Assert.That(usage, Does.Contain("Project Aegis — Mission Editor headless MCP tools"));
        Assert.That(usage, Does.Contain("Usage:"));

        var names = registry.Commands.Where(c => c.IsDispatchable).Select(c => c.Name).ToList();
        var lastIndex = -1;
        foreach (var name in names)
        {
            var index = usage.IndexOf(" -- " + name, StringComparison.Ordinal);
            Assert.That(index, Is.GreaterThan(lastIndex), $"usage missing or out of order: {name}");
            lastIndex = index;
        }
    }

    [Test]
    public void mcp_tool_names_match_mcp_tools_json()
    {
        var registry = CliCommandRegistry.Discover();
        var registryNames = registry.McpToolNames.ToHashSet(StringComparer.Ordinal);
        var manifestNames = ReadManifestToolNames();
        Assert.That(registryNames, Is.EquivalentTo(manifestNames));
    }

    [Test]
    public void dispatch_unknown_command_returns_exit_1_and_prints_usage()
    {
        var (exit, stdout, stderr) = RunCli("definitely_not_a_command");
        Assert.That(exit, Is.EqualTo(1));
        Assert.That(stderr, Does.Contain("Unknown command: definitely_not_a_command"));
        Assert.That(stdout, Does.Contain("Usage:"));
    }

    [Test]
    public void dispatch_empty_args_returns_exit_1_and_prints_usage()
    {
        var (exit, stdout, _) = RunCli();
        Assert.That(exit, Is.EqualTo(1));
        Assert.That(stdout, Does.Contain("Project Aegis — Mission Editor headless MCP tools"));
    }

    [Test]
    public void dispatch_scenario_validate_missing_path_preserves_exit_1()
    {
        var (exit, _, stderr) = RunCli("scenario_validate");
        Assert.That(exit, Is.EqualTo(1));
        Assert.That(stderr, Does.Contain("scenario_validate requires --path"));
    }

    [Test]
    public void dispatch_event_update_alias_is_wired()
    {
        var (exit, _, stderr) = RunCli("event_update");
        Assert.That(stderr, Does.Not.Contain("Unknown command"));
        Assert.That(exit, Is.EqualTo(1));
        Assert.That(stderr, Does.Contain("event_add requires --path"));
    }

    [Test]
    public void dispatch_gauntlet_oracle_eval_help_returns_exit_0()
    {
        var (exit, stdout, stderr) = RunCli("gauntlet_oracle_eval", "--help");
        Assert.That(exit, Is.EqualTo(0), stderr);
        Assert.That(stdout.Length + stderr.Length, Is.GreaterThan(0));
    }

    private static readonly string[] ExpectedDispatchNames =
    [
        "scenario_validate",
        "scenario_load",
        "scenario_save",
        "scenario_export_brief",
        "scenario_export",
        "scenario_simulate_sample",
        "scenario_create",
        "scenario_migrate_preview",
        "scenario_umpire_snapshot",
        "scenario_ai_scaffold",
        "aar_explain",
        "scenario_publish",
        "mission_add_patrol",
        "mission_add_strike",
        "mission_update_patrol",
        "mission_update_strike",
        "mission_add_ferry",
        "mission_add_support",
        "mission_update_ferry",
        "mission_update_support",
        "orbat_upsert_unit",
        "orbat_move_unit",
        "orbat_clone_unit",
        "reference_point_upsert",
        "scenario_undo",
        "mission_delete",
        "mission_list",
        "mission_clone",
        "mission_add_from_template",
        "mission_plan_suggest",
        "scenario_comms_status",
        "scenario_cyber_status",
        "scenario_near_future_spawn",
        "scenario_event_trace",
        "scenario_diff_summary",
        "event_add",
        "event_update",
        "event_delete",
        "event_validate",
        "side_list",
        "side_upsert",
        "side_delete",
        "timeline_list",
        "timeline_upsert",
        "timeline_delete",
        "catalog_intelligence_run",
        "catalog_entity_map",
        "catalog_write_propose",
        "catalog_write_approve",
        "catalog_import_markdown",
        "platform_export_xlsx",
        "platform_import_xlsx",
        "platform_diff_xlsx",
        "platform_design_propose",
        "catalog_platform_browse",
        "catalog_mount_loadout_quarantine_triage",
        "catalog_release_diff",
        "catalog_dependency_graph",
        "catalog_kill_chain_report",
        "catalog_link_report",
        "gauntlet_oracle_eval",
        "osint_staging_review",
        "osint_search",
    ];

    private static HashSet<string> ReadManifestToolNames()
    {
        var path = ResolveManifestPath();
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString())
            .Where(n => n != null)
            .Cast<string>()
            .ToHashSet(StringComparer.Ordinal);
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

    private sealed class StubCliCommand : ICliCommand
    {
        public StubCliCommand(string name, IReadOnlyList<string>? aliases = null)
        {
            Name = name;
            Aliases = aliases ?? Array.Empty<string>();
        }

        public string Name { get; }
        public IReadOnlyList<string> Aliases { get; }
        public IReadOnlyList<string> UsageLines { get; } = Array.Empty<string>();
        public IReadOnlyList<string> McpToolNames { get; } = Array.Empty<string>();
        public bool AttachValidationAfterMutation => false;
        public bool IsDispatchable => true;
        public int Execute(string[] args) => 0;
    }
}
