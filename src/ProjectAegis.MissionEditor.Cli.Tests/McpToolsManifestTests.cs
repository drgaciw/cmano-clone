namespace ProjectAegis.MissionEditor.Cli.Tests;

using System.Text.Json;
using Cli;
using NUnit.Framework;

[TestFixture]
public sealed class McpToolsManifestTests
{
    [Test]
    public void mcp_tools_json_lists_all_headless_verbs()
    {
        var path = ResolveManifestPath();
        using var doc = JsonDocument.Parse(File.ReadAllText(path));

        // S86-01 polish: assert manifest schema and structure
        Assert.That(doc.RootElement.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(2));
        Assert.That(doc.RootElement.GetProperty("description").GetString(), Is.EqualTo("Headless mission-editor MCP tool bindings (Unity-MCP host registers these commands)."));

        var tools = doc.RootElement.GetProperty("tools").EnumerateArray().ToList();
        var names = tools
            .Select(t => t.GetProperty("name").GetString())
            .Where(n => n != null)
            .ToHashSet(StringComparer.Ordinal);

        var registry = CliCommandRegistry.Discover();
        var requiredCliVerbs = registry.McpToolNames;
        Assert.That(requiredCliVerbs, Is.Not.Empty);

        foreach (var verb in requiredCliVerbs)
        {
            Assert.That(names, Does.Contain(verb));
        }

        foreach (var name in names)
        {
            Assert.That(requiredCliVerbs, Does.Contain(name), $"mcp-tools.json tool '{name}' is missing from the CLI command registry.");
        }

        // Every listed tool must have inputSchema (verb polish hygiene)
        foreach (var tool in tools)
        {
            var name = tool.GetProperty("name").GetString();
            if (requiredCliVerbs.Contains(name))
            {
                Assert.That(tool.TryGetProperty("inputSchema", out _), Is.True, $"MCP tool '{name}' missing inputSchema in manifest.");
            }
        }

        // DRG-747: mission_plan_suggest exposes opt-in provider fake args in the schema.
        var suggest = tools.Single(t => t.GetProperty("name").GetString() == "mission_plan_suggest");
        var props = suggest.GetProperty("inputSchema").GetProperty("properties");
        Assert.That(props.TryGetProperty("provider", out var providerProp), Is.True);
        Assert.That(providerProp.GetProperty("enum")[0].GetString(), Is.EqualTo("fake"));
        Assert.That(props.TryGetProperty("fixture", out _), Is.True);
        Assert.That(props.TryGetProperty("script", out _), Is.True);
        Assert.That(props.TryGetProperty("expectedEditVersion", out _), Is.True);
        Assert.That(props.TryGetProperty("currentEditVersion", out _), Is.True);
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
