// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>One part of a face, such as its frame or its title. It has exactly one of relief, picture, text and signs.</summary>
public sealed record CardPart
{
    /// <summary>Gets how far its left side is from the left side of the card.</summary>
    [DataValue("How far its left side is from the left side of the card.", Minimum = -1000, Maximum = 1000)]
    public required float X { get; init; }

    /// <summary>Gets how far its top is from the top of the card.</summary>
    [DataValue("How far its top is from the top of the card.", Minimum = -1000, Maximum = 1000)]
    public required float Y { get; init; }

    /// <summary>Gets its width.</summary>
    [DataValue("How wide it is.", Minimum = 0.1, Maximum = 2000)]
    public required float Width { get; init; }

    /// <summary>Gets its height.</summary>
    [DataValue("How high it is.", Minimum = 0.1, Maximum = 2000)]
    public required float Height { get; init; }

    /// <summary>Gets the kinds of card that have it.</summary>
    [DataValue("The kinds of card that have it. Left out, all have it.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets the grades of card that have it.</summary>
    [DataValue("The grades of card that have it. Left out, all have it.")]
    public IReadOnlyList<string>? Grades { get; init; }

    /// <summary>Gets what a card needs to have it.</summary>
    [DataValue("What the card has to have, such as attack for the plate below that number. Left out, it is always there.")]
    public CardPartNeed? Needs { get; init; }

    /// <summary>Gets something with a raised edge.</summary>
    [DataValue("Something with a raised edge, such as a frame, a gem or a crest.")]
    public CardReliefPart? Relief { get; init; }

    /// <summary>Gets the picture of the card.</summary>
    [DataValue("The picture of the card. It fills the whole part, so the part should be as wide for its height as the picture.")]
    public CardPicturePart? Picture { get; init; }

    /// <summary>Gets text that fits into the part.</summary>
    [DataValue("Text. It gets smaller until it fits into the part.")]
    public CardTextPart? Text { get; init; }

    /// <summary>Gets a row with the signs of the card.</summary>
    [DataValue("The signs of the card beside each other, such as those of its keywords.")]
    public CardSignsPart? Signs { get; init; }
}

/// <summary>What a card has to have before a part is drawn.</summary>
[JsonConverter(typeof(DataEnumConverter<CardPartNeed>))]
public enum CardPartNeed
{
    /// <summary>Nothing. The part is always there.</summary>
    Nothing,

    /// <summary>A cost.</summary>
    Cost,

    /// <summary>An attack.</summary>
    Attack,

    /// <summary>Health.</summary>
    Health,

    /// <summary>A text with its rules.</summary>
    Rules,

    /// <summary>A text that is only for the mood.</summary>
    Flavor,

    /// <summary>At least one sign at the moment.</summary>
    Signs,

    /// <summary>A picture that is there already.</summary>
    Picture,

    /// <summary>No picture, such as while it is still being read.</summary>
    NoPicture,
}

/// <summary>Something with a raised edge on a card.</summary>
public sealed record CardReliefPart
{
    /// <summary>Gets the name of its look.</summary>
    [DataValue("The name of its look. The grade, the group and the looks of this file are searched in this order.")]
    public required string Look { get; init; }

    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color. The grade, the group and the colors of this file are searched in this order.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color in its pattern.</summary>
    [DataValue("The name of the color in its pattern, and deep inside a gem. Left out, it is black.")]
    public string? SecondColor { get; init; }

    /// <summary>Gets the name of the color in which its pattern glows.</summary>
    [DataValue("The name of the color in which its pattern glows. Left out, it is white.")]
    public string? GlowColor { get; init; }

    /// <summary>Gets the name of its sign.</summary>
    [DataValue("The name of the sign whose form it has, when its look has the shape of a sign.")]
    public string? Sign { get; init; }

    /// <summary>Gets how much one sees of it.</summary>
    [DataValue("How much one sees of it, from 0 to 1. Left out, it is 1.", Minimum = 0, Maximum = 1)]
    public float? Strength { get; init; }

    /// <summary>Gets how strongly it shines into what is around it.</summary>
    [DataValue("How strong the soft light is that what glows has around it, from 0 to 1. Left out, there is none.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    /// <summary>Gets whether the light that sweeps over the picture goes on over it.</summary>
    [DataValue("Whether the light that sweeps over a living picture goes on over this part. Left out, it does not.")]
    public bool? CatchesShine { get; init; }
}

/// <summary>The picture of a card.</summary>
public sealed record CardPicturePart
{
    /// <summary>Gets how strongly its light shines into what is around it.</summary>
    [DataValue("How strong the soft light is that glowing eyes and gems have around them, from 0 to 1. Left out, there is none.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }
}

/// <summary>A text on a card that fits into its part.</summary>
public sealed record CardTextPart
{
    /// <summary>Gets what it says, one below the other.</summary>
    [DataValue("What it says, one below the other.")]
    public required IReadOnlyList<CardTextBlock> Blocks { get; init; }

    /// <summary>Gets the height of its lines when there is enough room.</summary>
    [DataValue("The height of its lines when there is enough room.", Minimum = 0.1, Maximum = 1000)]
    public required float Size { get; init; }

    /// <summary>Gets the height of its lines at which it does not get smaller any more.</summary>
    [DataValue("The height of its lines at which it does not get smaller any more. A text that needs smaller lines is a mistake that a test should find.", Minimum = 0.1, Maximum = 1000)]
    public required float LeastSize { get; init; }

    /// <summary>Gets how many lines it can have.</summary>
    [DataValue("How many lines each of its texts can have. Left out, as many as fit.", Minimum = 1, Maximum = 100)]
    public int? MostLines { get; init; }

    /// <summary>Gets where the lines are from left to right.</summary>
    [DataValue("Where its lines are from left to right. Left out, they are in the middle.")]
    public TextAlignment? Alignment { get; init; }

    /// <summary>Gets the name of the color of the line around the letters.</summary>
    [DataValue("The name of the color of the line around its letters. Left out, there is none.")]
    public string? Outline { get; init; }

    /// <summary>Gets how wide that line is.</summary>
    [DataValue("How wide that line is, as a part of the height of the text. Left out, it is 0.06.", Minimum = 0.01, Maximum = 0.12)]
    public float? OutlineWidth { get; init; }
}

/// <summary>One of the texts of a card.</summary>
public sealed record CardTextBlock
{
    /// <summary>Gets which text it is.</summary>
    [DataValue("Which text of the card it is.")]
    public required CardTextSource Source { get; init; }

    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color. The number of a card has the color from the looks of numbers in its place.")]
    public required string Color { get; init; }

    /// <summary>Gets how large it is for the size of the part.</summary>
    [DataValue("How large it is compared with the size of the part. Left out, it is 1.", Minimum = 0.1, Maximum = 4)]
    public float? Scale { get; init; }

    /// <summary>Gets how much room is above it when another text comes before it.</summary>
    [DataValue("How much room is above it when another text comes before it, in heights of a line. Left out, there is none.", Minimum = 0, Maximum = 10)]
    public float? Gap { get; init; }
}

/// <summary>Where the words of a text on a card come from.</summary>
[JsonConverter(typeof(DataEnumConverter<CardTextSource>))]
public enum CardTextSource
{
    /// <summary>Its name.</summary>
    Title,

    /// <summary>The line that says what kind of card it is.</summary>
    KindLine,

    /// <summary>What it does.</summary>
    Rules,

    /// <summary>A text that is only for the mood.</summary>
    Flavor,

    /// <summary>What it costs. It can change while it is shown.</summary>
    Cost,

    /// <summary>Its attack. It can change while it is shown.</summary>
    Attack,

    /// <summary>Its health. It can change while it is shown.</summary>
    Health,
}

/// <summary>A row with the signs of a card.</summary>
public sealed record CardSignsPart
{
    /// <summary>Gets the name of the color of the signs.</summary>
    [DataValue("The name of the color of the signs.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of the line around them.</summary>
    [DataValue("The name of the color of the line around the signs. Left out, there is none.")]
    public string? Outline { get; init; }

    /// <summary>Gets the name of the look of what is behind each sign.</summary>
    [DataValue("The name of the look of what is behind each sign. Left out, there is nothing.")]
    public string? Back { get; init; }

    /// <summary>Gets the name of the color of what is behind each sign.</summary>
    [DataValue("The name of the color of what is behind each sign.")]
    public string? BackColor { get; init; }

    /// <summary>Gets how large a sign is compared with what is behind it.</summary>
    [DataValue("How large a sign is compared with what is behind it. Left out, it is 0.7.", Minimum = 0.1, Maximum = 2)]
    public float? SignScale { get; init; }

    /// <summary>Gets how much room is between two signs.</summary>
    [DataValue("How much room is between two signs. They move together when there are too many for the part. Left out, it is 1.", Minimum = 0, Maximum = 100)]
    public float? Gap { get; init; }

    /// <summary>Gets where the row is in its part.</summary>
    [DataValue("Where the row is in its part, from left to right. Left out, it is in the middle.")]
    public TextAlignment? Alignment { get; init; }
}
