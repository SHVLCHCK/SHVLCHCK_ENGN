// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Dragging;

namespace Shvlchck.Games.Spaces.Cards.DeckAndHand;

/// <summary>The contents of <c>placeholder_deck-and-hand.json</c>.</summary>
internal sealed record DeckAndHandFile
{
    public const string FileName = "cards/deck-and-hand/placeholder_deck-and-hand.json";
    public const string DeckFileName = "cards/deck-and-hand/placeholder_deck.json";

    public static DataFormat<DeckAndHandFile> Format { get; } = new(
        "deck-and-hand", version: 1, "A deck, two hands, and places for cards.", DeckAndHandJson.Default.DeckAndHandFile);

    [DataValue("How many cards each side gets.", Minimum = 1, Maximum = 20)]
    public required int CardsDealt { get; init; }

    [DataValue("How many cards a hand can hold.", Minimum = 1, Maximum = 20)]
    public required int MostInHand { get; init; }

    [DataValue("How many tiles the picture shows from left to right.", Minimum = 1, Maximum = 1000)]
    public required float TilesWide { get; init; }

    [DataValue("How many tiles the picture shows from top to bottom.", Minimum = 1, Maximum = 1000)]
    public required float TilesHigh { get; init; }

    [DataValue("Where the deck lies.")]
    public required CardSpread Deck { get; init; }

    [DataValue("How the player's hand lies.")]
    public required CardSpread Hand { get; init; }

    [DataValue("How the other hand lies.")]
    public required CardSpread OtherHand { get; init; }

    [DataValue("The places for cards, at least one.")]
    public required IReadOnlyList<CardSpread> Places { get; init; }

    [DataValue("How dragging feels.")]
    public required DragSettings Dragging { get; init; }

    [DataValue("The line at the top, where {deck} is how many cards the deck has.")]
    public required string TopText { get; init; }

    [DataValue("The line at the top after a card did not fit.")]
    public required string RefusedText { get; init; }

    [DataValue("The line at the top when the hand is full or the deck is empty.")]
    public required string NoCardText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {card-draw}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when something is not possible.", FileExtension = ".wav")]
    public required string RefusedSound { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(DeckAndHandFile))]
internal sealed partial class DeckAndHandJson : JsonSerializerContext;
