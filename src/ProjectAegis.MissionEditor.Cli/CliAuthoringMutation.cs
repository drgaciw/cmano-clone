namespace ProjectAegis.MissionEditor.Cli;

using System.Text;
using System.Text.Json;

/// <summary>
/// Shared AME-8.1 post-mutation validation attach used by authoring CLI verbs.
/// </summary>
public static class CliAuthoringMutation
{
    /// <summary>
    /// Runs <paramref name="run"/>, then on success re-validates
    /// <paramref name="scenarioPath"/> and attaches current findings.
    /// </summary>
    public static int Run(Func<int> run, string? scenarioPath)
    {
        var originalOut = Console.Out;
        using var captured = new StringWriter();
        int exit;
        Console.SetOut(captured);
        try
        {
            exit = run();
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var mutationText = captured.ToString();
        if (exit != 0 || string.IsNullOrWhiteSpace(scenarioPath) || !File.Exists(scenarioPath))
        {
            originalOut.Write(mutationText);
            return exit;
        }

        try
        {
            using var mutationDoc = JsonDocument.Parse(mutationText);
            using var validationWriter = new StringWriter();
            ScenarioValidateCommand.Run(scenarioPath, quiet: false, validationWriter);
            using var validationDoc = JsonDocument.Parse(validationWriter.ToString());

            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                foreach (var prop in mutationDoc.RootElement.EnumerateObject())
                {
                    if (string.Equals(prop.Name, "validation", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    prop.WriteTo(writer);
                }

                writer.WritePropertyName("validation");
                validationDoc.RootElement.WriteTo(writer);
                writer.WriteEndObject();
            }

            originalOut.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
            return exit;
        }
        catch (JsonException)
        {
            originalOut.Write(mutationText);
            return exit;
        }
    }

    /// <summary>Writes an OK payload with attached validation findings.</summary>
    public static int WriteOkWithValidation(TextWriter output, string scenarioPath, Dictionary<string, object?> payload)
    {
        using var validationWriter = new StringWriter();
        ScenarioValidateCommand.Run(scenarioPath, quiet: false, validationWriter);
        using var validationDoc = JsonDocument.Parse(validationWriter.ToString());
        payload["validation"] = JsonSerializer.Deserialize<JsonElement>(validationDoc.RootElement.GetRawText());
        return McpToolResult.WriteOk(output, payload);
    }

    /// <summary>Reads <c>--path</c> from arguments after the command name.</summary>
    public static string? MutationPath(string[] args) => CliArgParser.GetFlag(args, "--path");
}
