// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>meadow.json</c>: a hero, and a map with enemies.</summary>
internal sealed record MeadowFile
{
    public const string FileName = "meadow.json";

    public static DataFormat<MeadowFile> Format { get; } = new(
        "meadow", version: 1, "A hero, and a map with enemies.", MeadowJson.Default.MeadowFile);

    [DataValue("How the hero walks.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("What the hero can take, and what happens when somebody hits them.")]
    public required FighterSettings Hero { get; init; }

    [DataValue("The map. The mark 'hero' is there once, and an enemy of enemies.json begins at each other mark.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MeadowFile))]
internal sealed partial class MeadowJson : JsonSerializerContext;
