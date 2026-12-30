// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Cli.New;

/// <summary>
/// The contents of <c>engine-version.json</c> in a new game's folder. It tells whoever goes on with the game, a person or an AI
/// model, which version of the engine the game was started with. No program needs it.
/// </summary>
internal sealed record EngineVersionFile
{
    public const string FileName = "engine-version.json";

    public static DataFormat<EngineVersionFile> Format { get; } = new(
        "engine-version", version: 1, "The version of the engine that a game was started with.",
        EngineVersionJson.Default.EngineVersionFile);

    [DataValue(
        "The version of the engine that the game was started with. It stays as it is when the engine gets a newer version.",
        Pattern = @"^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$",
        PatternMeaning = "four numbers with dots between them, such as 26.12.8.8")]
    public required string StartedWith { get; init; }

    /// <summary>Writes the file of a game that is started with this engine.</summary>
    /// <param name="gameFolder">The full path of the new game's folder.</param>
    /// <param name="schemasFolder">The way from there to the folder with the engine's schemas, with forward slashes.</param>
    public static void Write(string gameFolder, string schemasFolder)
    {
        File.WriteAllText(Path.Combine(gameFolder, FileName), $$"""
            {
              "$schema": "{{schemasFolder}}/{{Format.SchemaFileName}}",
              "formatVersion": 1,
              "startedWith": "{{EngineInfo.Version}}"
            }

            """);
    }
}

/// <summary>The code that .NET generates to read the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EngineVersionFile))]
internal sealed partial class EngineVersionJson : JsonSerializerContext;
