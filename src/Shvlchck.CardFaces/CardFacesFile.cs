// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>The contents of a file that says what the cards of a game look like, such as <c>card-faces.json</c>.</summary>
/// <remarks>
/// The format is <c>schemas/card-faces.schema.json</c>. Read it with <see cref="CardPainter.Load"/>. All places and lengths are in the units of the card
/// itself: 0, 0 is its upper left corner, and <see cref="Width"/>, <see cref="Height"/> is the lower right one.
/// </remarks>
public sealed record CardFacesFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<CardFacesFile> Format { get; } = new(
        "card-faces",
        version: 1,
        "What the cards of a game look like: frames, gems, texts, numbers and signs, and where each of them is.",
        CardFacesJson.Default.CardFacesFile);

    /// <summary>Gets the font's file.</summary>
    [DataValue("The JSON file of the font for all texts and numbers.", FileExtension = ".json")]
    public required string Font { get; init; }

    /// <summary>Gets the file with the signs.</summary>
    [DataValue("The file with the signs, such as crests and the signs of keywords.", FileExtension = ".json")]
    public required string Signs { get; init; }

    /// <summary>Gets how wide a card is in its own units.</summary>
    [DataValue("How wide a card is in its own units. All places and lengths in this file are in these units.", Minimum = 1, Maximum = 1000)]
    public required float Width { get; init; }

    /// <summary>Gets how high a card is in its own units.</summary>
    [DataValue("How high a card is in its own units.", Minimum = 1, Maximum = 1000)]
    public required float Height { get; init; }

    /// <summary>Gets the colors that all cards share.</summary>
    [DataValue("Colors that all cards share, by names of your own.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    /// <summary>Gets the materials by names of the game's own.</summary>
    [DataValue("What frames, gems and plates are made of, by names of your own.")]
    public required IReadOnlyDictionary<string, ReliefLook> Looks { get; init; }

    /// <summary>Gets what is different for each group of cards, such as a faction.</summary>
    [DataValue("What is different for each group of cards, such as a faction, by the names of the groups.")]
    public required IReadOnlyDictionary<string, CardStyle> Groups { get; init; }

    /// <summary>Gets what is different for each grade of cards, such as how rare they are.</summary>
    [DataValue("What is different for each grade of cards, such as how rare they are, by the names of the grades. A grade comes before the group.")]
    public IReadOnlyDictionary<string, CardStyle>? Grades { get; init; }

    /// <summary>Gets how numbers look.</summary>
    [DataValue("How the numbers look, and how changed ones are different.")]
    public required CardNumberLooks Numbers { get; init; }

    /// <summary>Gets the faces by names of the game's own.</summary>
    [DataValue("The faces, by names of your own, such as small, large and back. The parts are drawn in their order.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<CardPart>> Faces { get; init; }

    /// <summary>Gets the marks by names of the game's own.</summary>
    [DataValue("What shows the state of a card, by names of your own, such as frozen or chosen.")]
    public IReadOnlyDictionary<string, CardMark>? Marks { get; init; }

    /// <summary>Gets the shadow of a card.</summary>
    [DataValue("The shadow on the table below a card. Left out, cards have none.")]
    public CardShadow? Shadow { get; init; }
}

/// <summary>What is different for one group or grade of cards.</summary>
public sealed record CardStyle
{
    /// <summary>Gets its colors by the names that the parts use.</summary>
    [DataValue("Its colors, by the names that the parts use.")]
    public IReadOnlyDictionary<string, Color>? Colors { get; init; }

    /// <summary>Gets which looks it uses in place of others.</summary>
    [DataValue("Which looks it uses, by the names that the parts use. Each value is a name from the looks of this file.")]
    public IReadOnlyDictionary<string, string>? Looks { get; init; }

    /// <summary>Gets which signs it uses.</summary>
    [DataValue("Which signs it uses, by the names that the parts use, such as its crest. Each value is a name from the file with the signs.")]
    public IReadOnlyDictionary<string, string>? Signs { get; init; }
}

/// <summary>How the numbers on cards look.</summary>
public sealed record CardNumberLooks
{
    /// <summary>Gets the look of a number that is as printed.</summary>
    [DataValue("A number that is as printed.")]
    public required CardNumberLook Usual { get; init; }

    /// <summary>Gets the look of a number that is better for the card than printed.</summary>
    [DataValue("A number that something made better.")]
    public required CardNumberLook Better { get; init; }

    /// <summary>Gets the look of a number that is worse for the card than printed.</summary>
    [DataValue("A number that something made worse.")]
    public required CardNumberLook Worse { get; init; }

    /// <summary>Gets the look of health that damage made smaller.</summary>
    [DataValue("Health that is lower because of damage.")]
    public required CardNumberLook Damaged { get; init; }
}

/// <summary>How a number looks.</summary>
public sealed record CardNumberLook
{
    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of the line around it.</summary>
    [DataValue("The name of the color of the line around it. Left out, it is the one of the text.")]
    public string? Outline { get; init; }

    /// <summary>Gets the sign beside it, so that nobody has to tell colors apart.</summary>
    [DataValue("The name of a small sign at its upper right corner, so that nobody has to tell colors apart.")]
    public string? Sign { get; init; }
}

/// <summary>What is drawn below and above a card to show its state.</summary>
public sealed record CardMark
{
    /// <summary>Gets what is drawn before the card.</summary>
    [DataValue("What is drawn below the card, such as a light around it. Only parts with a relief are possible.")]
    public IReadOnlyList<CardPart>? Below { get; init; }

    /// <summary>Gets what is drawn after the card.</summary>
    [DataValue("What is drawn over the card, such as ice or a sign. Only parts with a relief are possible.")]
    public IReadOnlyList<CardPart>? Above { get; init; }
}

/// <summary>The shadow on the table below a card.</summary>
public sealed record CardShadow
{
    /// <summary>Gets the name of its look.</summary>
    [DataValue("The name of its look. Its material should be shadow.")]
    public required string Look { get; init; }

    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color.")]
    public required string Color { get; init; }

    /// <summary>Gets how far it moves to the side when the card is lifted.</summary>
    [DataValue("How far it moves away to the lower right for each unit that the card is above the table. Left out, it is 0.5.", Minimum = 0, Maximum = 4)]
    public float? Slant { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardFacesFile))]
internal sealed partial class CardFacesJson : JsonSerializerContext;
