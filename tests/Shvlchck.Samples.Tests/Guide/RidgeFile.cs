// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>ridge.json</c>: a hero, and a map with enemies.</summary>
internal sealed record RidgeFile
{
    public const string FileName = "ridge.json";

    public static DataFormat<RidgeFile> Format { get; } = new(
        "ridge", version: 1, "A hero, and a map with enemies.", RidgeJson.Default.RidgeFile);

    [DataValue("What the hero can take, and what happens when they are hit or jump on somebody.")]
    public required FighterSettings Hero { get; init; }

    [DataValue("The map. The mark 'hero' is there once, and an enemy of enemies.json begins at each other mark.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RidgeFile))]
internal sealed partial class RidgeJson : JsonSerializerContext;
