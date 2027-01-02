// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>table.json</c>: where the cards lie, and how they move.</summary>
internal sealed record CardGameFile
{
    public static DataFormat<CardGameFile> Format { get; } = new(
        "card-game", version: 1, "Where the cards lie, and how they move.", CardGameJson.Default.CardGameFile);

    [DataValue("How large the cards are.")]
    public required CardSize Size { get; init; }

    [DataValue("How the cards move.")]
    public required CardMovementSettings Motion { get; init; }

    [DataValue("Where the deck lies.")]
    public required CardSpread Deck { get; init; }

    [DataValue("How the player's hand lies.")]
    public required CardSpread Hand { get; init; }

    [DataValue("How the other hand lies.")]
    public required CardSpread OtherHand { get; init; }

    [DataValue("Where the cards go that were played.")]
    public required CardSpread Pile { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardGameFile))]
internal sealed partial class CardGameJson : JsonSerializerContext;
