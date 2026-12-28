// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>
/// The contents of a file such as <c>figures/heroine.json</c>: the pictures of a person in parts, and which numbers choose each picture. The
/// art program of this game writes it together with the picture.
/// </summary>
/// <remarks>All places are in pixels of the picture. X goes right from the middle of the person, and Y goes up from their lower edge.</remarks>
internal sealed record FigureFile
{
    public static DataFormat<FigureFile> Format { get; } = new(
        "figure",
        version: 1,
        "The pictures of a person in parts. The art program of the game writes this file together with the picture.",
        WellSpokenJson.Default.FigureFile);

    [DataValue("The picture with all parts.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("The height below which nothing moves when the person leans or breathes.", Minimum = 0, Maximum = 1000)]
    public required int HipsY { get; init; }

    [DataValue("The height of the shoulders, which move the most.", Minimum = 1, Maximum = 1000)]
    public required int ShouldersY { get; init; }

    [DataValue("The height around which the head tilts.", Minimum = 1, Maximum = 1000)]
    public required int NeckY { get; init; }

    [DataValue("The height of the eyes, so that others know where to look.", Minimum = 1, Maximum = 1000)]
    public required int EyesY { get; init; }

    [DataValue("The numbers that choose the pictures, and how many pictures there are for each.")]
    public required IReadOnlyList<FigureRange> Values { get; init; }

    [DataValue("The parts, from the back to the front.")]
    public required IReadOnlyList<FigurePart> Parts { get; init; }
}

/// <summary>A number that chooses a picture, such as how far the head is turned.</summary>
internal sealed record FigureRange
{
    [DataValue("Which number it is.")]
    public required FigureValue Value { get; init; }

    [DataValue("The number of the first picture.", Minimum = -10, Maximum = 10)]
    public required float From { get; init; }

    [DataValue("The number of the last picture.", Minimum = -10, Maximum = 10)]
    public required float To { get; init; }

    [DataValue("How many pictures there are from the first to the last.", Minimum = 2, Maximum = 100)]
    public required int Count { get; init; }
}

/// <summary>A part of a person that moves or changes on its own, such as the mouth.</summary>
internal sealed record FigurePart
{
    [DataValue("Its name. It only helps to read the file.")]
    public required string Name { get; init; }

    [DataValue("With what it moves.")]
    public required FigureAnchor Follows { get; init; }

    [DataValue("The size of its pictures, and where they are.")]
    public required FigureCell Cell { get; init; }

    [DataValue("The height of the upper edge of its pictures.", Minimum = 1, Maximum = 1000)]
    public required int Top { get; init; }

    [DataValue("The left edge of its pictures, for each step of its first number.")]
    public required IReadOnlyList<int> Lefts { get; init; }

    [DataValue("The numbers that choose its picture.")]
    public required IReadOnlyList<FigureValue> Values { get; init; }

    [DataValue("Which picture shows each combination of the numbers. The last number changes fastest.")]
    public required IReadOnlyList<int> Cells { get; init; }
}

/// <summary>Where the pictures of a part are. They stand in rows, from left to right.</summary>
internal sealed record FigureCell
{
    [DataValue("The width of a picture.", Minimum = 1, Maximum = 2048)]
    public required int Width { get; init; }

    [DataValue("The height of a picture.", Minimum = 1, Maximum = 2048)]
    public required int Height { get; init; }

    [DataValue("How many pictures stand in one row.", Minimum = 1, Maximum = 2048)]
    public required int Columns { get; init; }

    [DataValue("The row of pixels in the whole picture where the pictures of this part begin.", Minimum = 0, Maximum = 8191)]
    public required int FirstRow { get; init; }
}

/// <summary>With what a part of a person moves.</summary>
[JsonConverter(typeof(DataEnumConverter<FigureAnchor>))]
internal enum FigureAnchor
{
    /// <summary>It leans and breathes, more at the shoulders than at the hips.</summary>
    Body,

    /// <summary>It moves with the shoulders, and tilts around the neck.</summary>
    Head,

    /// <summary>It moves with the head, and up and down with the chin.</summary>
    Face,

    /// <summary>It moves with the face, and up and down on its own.</summary>
    Brows,
}

/// <summary>A number that chooses pictures.</summary>
[JsonConverter(typeof(DataEnumConverter<FigureValue>))]
internal enum FigureValue
{
    /// <summary>From -1 for left to 1 for right.</summary>
    HeadTurn,

    /// <summary>From -1 for left to 1 for right.</summary>
    BodyTurn,

    /// <summary>Hair and clothes that hang, from -1 for left to 1 for right.</summary>
    HairSwing,

    /// <summary>0 for closed eyes, 1 for open as usual, and more for wide open.</summary>
    Lids,

    /// <summary>How far the lower lids are up, from 0 to 1.</summary>
    EyeSmile,

    /// <summary>From -1 for left to 1 for right.</summary>
    LookX,

    /// <summary>From -1 for down to 1 for up.</summary>
    LookY,

    /// <summary>Above 0 for worried, and below 0 for angry.</summary>
    BrowTilt,

    /// <summary>From -1 for sad to 1 for a smile.</summary>
    MouthCurve,

    /// <summary>From 0 for closed to 1.</summary>
    MouthOpen,

    /// <summary>1 is as usual.</summary>
    MouthWidth,

    /// <summary>-1 for a hand on the hip, 0 for hanging and 1 for a hand in front of the chest.</summary>
    LeftArm,

    /// <summary>The same for the arm on the right side of the picture.</summary>
    RightArm,

    /// <summary>From -1 for laid back to 1 for up.</summary>
    Ears,
}
