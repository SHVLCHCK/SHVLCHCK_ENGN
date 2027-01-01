// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>farm.json</c>.</summary>
internal sealed record FarmFile
{
    public static DataFormat<FarmFile> Format { get; } = new(
        "farm", version: 1, "A farm with a house and a fence, seen from above.", FarmJson.Default.FarmFile);

    [DataValue("The map. Its marks are the names in ground.json, and those of the people.")]
    public required TileMapEntry Map { get; init; }

    [DataValue("How everybody looks, by the marks on which they stand.")]
    public required IReadOnlyDictionary<string, MapFigureLook> People { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FarmFile))]
internal sealed partial class FarmJson : JsonSerializerContext;
