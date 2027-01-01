// 270101_code
// 270101_documentation
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>The contents of <c>placeholder_cards.json</c>: how the plain cards look, move and sound in all spaces with cards.</summary>
internal sealed record CardsLook
{
    public const string FileName = "placeholder_cards.json";

    public static DataFormat<CardsLook> Format { get; } = new(
        "plain-cards", version: 1, "How the plain cards look, move and sound in all spaces with cards.", SharedJson.Default.CardsLook);

    [DataValue("How large a card is, in tiles.")]
    public required CardSize Size { get; init; }

    [DataValue("How the cards move.")]
    public required CardMovementSettings Motion { get; init; }

    [DataValue("The printed side.")]
    public required Color Front { get; init; }

    [DataValue("The other side.")]
    public required Color Back { get; init; }

    [DataValue("The block in the middle of the other side.")]
    public required Color BackMark { get; init; }

    [DataValue("The edge of each card.")]
    public required Color Edge { get; init; }

    [DataValue("The line around the place for a card.")]
    public required Color Place { get; init; }

    [DataValue("The same while the place takes the card that the player carries.")]
    public required Color Goal { get; init; }

    [DataValue("The color of each group. A card of another group has the color of the edge.")]
    public required IReadOnlyDictionary<string, Color> Groups { get; init; }

    [DataValue("What is written on a card in place of its number, such as A for 1.")]
    public required IReadOnlyDictionary<string, string> NumberTexts { get; init; }

    [DataValue("How high the number is, as a share of the height of the card.", Minimum = 0.05, Maximum = 1)]
    public required float NumberShare { get; init; }

    [DataValue("How high the count of the cards in a pile is, in tiles.", Minimum = 0.05, Maximum = 5)]
    public required float CountTiles { get; init; }

    [DataValue("How far beside a place the mouse still finds it, in tiles.", Minimum = 0, Maximum = 5)]
    public required float Margin { get; init; }

    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue("The sound when a card sets off.", FileExtension = ".wav")]
    public required string SetOffSound { get; init; }

    [DataValue("The sound when a card is turned over.", FileExtension = ".wav")]
    public required string TurnSound { get; init; }
}
