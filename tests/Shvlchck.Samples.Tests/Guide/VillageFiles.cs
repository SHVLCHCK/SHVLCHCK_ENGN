// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>village.json</c>.</summary>
internal sealed record VillageFile
{
    public static DataFormat<VillageFile> Format { get; } = new(
        "village", version: 1, "How a small game in a village plays.", VillageJson.Default.VillageFile);

    [DataValue("How she and her dog walk.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("How the picture changes between two areas.")]
    public required FadeSettings Fade { get; init; }

    [DataValue("The box in which people talk.")]
    public required ConversationStyle Talk { get; init; }
}

/// <summary>The contents of a file in <c>areas</c>.</summary>
internal sealed record VillageAreaFile
{
    public static DataFormat<VillageAreaFile> Format { get; } = new(
        "village-area", version: 1, "One area, seen from above.", VillageJson.Default.VillageAreaFile);

    [DataValue("The name of the area, as the player sees it.")]
    public required string Name { get; init; }

    [DataValue("The ways to other areas, by the mark of their tiles.")]
    public required IReadOnlyDictionary<string, AreaExit> Exits { get; init; }

    [DataValue("The ground, with only the shapes 'empty' and 'solid'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(VillageFile))]
[JsonSerializable(typeof(VillageAreaFile))]
internal sealed partial class VillageJson : JsonSerializerContext;
