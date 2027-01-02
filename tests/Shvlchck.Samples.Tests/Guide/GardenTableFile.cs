// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>garden-table.json</c>: where the cards of a match lie, and how they move.</summary>
internal sealed record GardenTableFile
{
    public static DataFormat<GardenTableFile> Format { get; } = new(
        "garden-table", version: 1, "Where the cards of a match lie, and how they move.", GardenTableJson.Default.GardenTableFile);

    [DataValue("How large the cards are.")]
    public required CardSize Size { get; init; }

    [DataValue("How the cards move.")]
    public required CardMovementSettings Motion { get; init; }

    [DataValue("How the cards of each place lie on the side of the player. On the other side, everything lies the same way, but further up.")]
    public required IReadOnlyDictionary<string, CardSpread> Spreads { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GardenTableFile))]
internal sealed partial class GardenTableJson : JsonSerializerContext;
