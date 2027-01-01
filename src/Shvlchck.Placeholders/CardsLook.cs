// 270101_code
// 270101_documentation
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Placeholders;

/// <summary>The contents of <c>placeholder_cards.json</c>: how the plain cards look, move and sound everywhere in a game.</summary>
public sealed record CardsLook
{
    /// <summary>The name of the file in the data folder.</summary>
    public const string FileName = "placeholder_cards.json";

    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<CardsLook> Format { get; } = new(
        "placeholder-cards", version: 1, "How the plain cards look, move and sound everywhere in a game.", PlaceholdersJson.Default.CardsLook);

    /// <summary>Gets how large a card is, in tiles.</summary>
    [DataValue("How large a card is, in tiles.")]
    public required CardSize Size { get; init; }

    /// <summary>Gets how the cards move.</summary>
    [DataValue("How the cards move.")]
    public required CardMovementSettings Motion { get; init; }

    /// <summary>Gets the printed side.</summary>
    [DataValue("The printed side.")]
    public required Color Front { get; init; }

    /// <summary>Gets the other side.</summary>
    [DataValue("The other side.")]
    public required Color Back { get; init; }

    /// <summary>Gets the block in the middle of the other side.</summary>
    [DataValue("The block in the middle of the other side.")]
    public required Color BackMark { get; init; }

    /// <summary>Gets the edge of each card.</summary>
    [DataValue("The edge of each card.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the line around the place for a card.</summary>
    [DataValue("The line around the place for a card.")]
    public required Color Place { get; init; }

    /// <summary>Gets the same while the place takes the card that the player carries.</summary>
    [DataValue("The same while the place takes the card that the player carries.")]
    public required Color Goal { get; init; }

    /// <summary>Gets the color of each group. A card of another group has the color of the edge.</summary>
    [DataValue("The color of each group. A card of another group has the color of the edge.")]
    public required IReadOnlyDictionary<string, Color> Groups { get; init; }

    /// <summary>Gets what is written on a card in place of its number, such as A for 1.</summary>
    [DataValue("What is written on a card in place of its number, such as A for 1.")]
    public required IReadOnlyDictionary<string, string> NumberTexts { get; init; }

    /// <summary>Gets how high the number is, as a share of the height of the card.</summary>
    [DataValue("How high the number is, as a share of the height of the card.", Minimum = 0.05, Maximum = 1)]
    public required float NumberShare { get; init; }

    /// <summary>Gets how high the count of the cards in a pile is, in tiles.</summary>
    [DataValue("How high the count of the cards in a pile is, in tiles.", Minimum = 0.05, Maximum = 5)]
    public required float CountTiles { get; init; }

    /// <summary>Gets how far beside a place the mouse still finds it, in tiles.</summary>
    [DataValue("How far beside a place the mouse still finds it, in tiles.", Minimum = 0, Maximum = 5)]
    public required float Margin { get; init; }

    /// <summary>Gets the font.</summary>
    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    /// <summary>Gets the sound when a card sets off.</summary>
    [DataValue("The sound when a card sets off.", FileExtension = ".wav")]
    public required string SetOffSound { get; init; }

    /// <summary>Gets the sound when a card is turned over.</summary>
    [DataValue("The sound when a card is turned over.", FileExtension = ".wav")]
    public required string TurnSound { get; init; }
}
