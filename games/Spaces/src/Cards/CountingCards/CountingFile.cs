// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Cards.CountingCards;

/// <summary>The contents of <c>placeholder_counting-cards.json</c>.</summary>
internal sealed record CountingFile
{
    public const string FileName = "cards/counting-cards/placeholder_counting-cards.json";
    public const string DeckFileName = "cards/counting-cards/placeholder_deck.json";

    public static DataFormat<CountingFile> Format { get; } = new(
        "counting-cards", version: 1, "A game in which the numbers of cards count, against a dealer.", CountingJson.Default.CountingFile);

    [DataValue("The rules.")]
    public required CountingRules Rules { get; init; }

    [DataValue("How many tiles the picture shows from left to right.", Minimum = 1, Maximum = 1000)]
    public required float TilesWide { get; init; }

    [DataValue("How many tiles the picture shows from top to bottom.", Minimum = 1, Maximum = 1000)]
    public required float TilesHigh { get; init; }

    [DataValue("Where the deck lies.")]
    public required CardSpread Deck { get; init; }

    [DataValue("How the cards of the player lie.")]
    public required CardSpread Player { get; init; }

    [DataValue("How the cards of the dealer lie.")]
    public required CardSpread Dealer { get; init; }

    [DataValue("Where the used cards lie.")]
    public required CardSpread Used { get; init; }

    [DataValue("The words.")]
    public required CountingTexts Texts { get; init; }

    [DataValue("The sound of a round that the player wins.", FileExtension = ".wav")]
    public required string WonSound { get; init; }

    [DataValue("The sound of a round that the player loses.", FileExtension = ".wav")]
    public required string LostSound { get; init; }
}

/// <summary>The numbers in the rules.</summary>
internal sealed record CountingRules
{
    [DataValue("What both sides want to reach. Whoever has more loses.", Minimum = 12, Maximum = 100)]
    public required int Goal { get; init; }

    [DataValue("How much a card counts at most, whatever its number is.", Minimum = 1, Maximum = 100)]
    public required int MostOfCard { get; init; }

    [DataValue("How much more than 1 an ace counts when there is room for it.", Minimum = 0, Maximum = 100)]
    public required int MoreForAce { get; init; }

    [DataValue("The dealer takes cards until they have this much.", Minimum = 1, Maximum = 100)]
    public required int DealerStopsAt { get; init; }

    [DataValue("With fewer cards than this in the deck, all cards are shuffled before the next round.", Minimum = 4, Maximum = 1000)]
    public required int LeastInDeck { get; init; }
}

/// <summary>What the player reads. All lines at the top know {own}, {dealer}, {won}, {lost} and {even}.</summary>
internal sealed record CountingTexts
{
    [DataValue("The line at the top while the player can take a card.")]
    public required string Playing { get; init; }

    [DataValue("The line at the top while the last cards of a round are still on their way.")]
    public required string Waiting { get; init; }

    [DataValue("The line at the top when the player has won.")]
    public required string Won { get; init; }

    [DataValue("The line at the top when the dealer has won.")]
    public required string Lost { get; init; }

    [DataValue("The line at the top when both have the same.")]
    public required string Even { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {card-draw}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom after a round.")]
    public required string Again { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CountingFile))]
internal sealed partial class CountingJson : JsonSerializerContext;
