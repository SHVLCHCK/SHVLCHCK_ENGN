// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.JointedFigures;

namespace Shvlchck.CartoonArt;

/// <summary>
/// A figure made of simple round shapes, whose pieces <see cref="CartoonPainter"/> draws from several sides. All places are lists of three
/// numbers: forward, up, and to the figure's right. The ground is at height 0, and its feet stand around the middle.
/// </summary>
internal sealed record CartoonFigureFile
{
    public static DataFormat<CartoonFigureFile> Format { get; } = new(
        "figure", version: 2, "A cartoon figure made of round shapes, for the art program.", CartoonJson.Default.CartoonFigureFile);

    [DataValue("How many pixels of the picture are as long as 1 in this file.", Minimum = 0.1, Maximum = 20)]
    public required float PixelsPerUnit { get; init; }

    [DataValue("How far from above the figure is seen, in degrees. The more it is, the more of the top of the head shows.", Minimum = 0, Maximum = 60)]
    public required float DegreesFromAbove { get; init; }

    [DataValue("The lines around the figure and between its parts.")]
    public required CartoonLines Lines { get; init; }

    [DataValue("The light that decides which tone of a color shows. It stays in front of what is drawn, from whatever side.")]
    public required CartoonLight Light { get; init; }

    [DataValue("How high the standing figure is, from the ground to its top. The game makes this as high as its own files say.", Minimum = 0.1, Maximum = 10000)]
    public required float Height { get; init; }

    [DataValue("The joints of the figure, and which picture hangs on which of them. The game gets the same.")]
    public required JointedBuild Build { get; init; }

    [DataValue("The pictures of which the build speaks. Each is drawn alone and from several sides.")]
    public required IReadOnlyDictionary<string, CartoonPieceEntry> Pictures { get; init; }

    [DataValue("The shapes of which the pictures are made. Where two of them meet, there is a line.")]
    public required IReadOnlyDictionary<string, CartoonPart> Parts { get; init; }
}

/// <summary>Some parts that move together, and from where they are drawn.</summary>
internal sealed record CartoonPieceEntry
{
    [DataValue(
        "The names of its shapes. One that the figure has on both sides is there twice, but only once in a picture that the build also uses mirrored.")]
    public required IReadOnlyList<string> Parts { get; init; }

    [DataValue(
        "From where it is drawn, in degrees around it: 0 is the front, 90 its right side, and 180 its back. The game mirrors the pictures for the other side.",
        Minimum = -180, Maximum = 180)]
    public required IReadOnlyList<float> Around { get; init; }

    [DataValue("How far from above it is drawn, in degrees. Each goes with each of the directions around it.", Minimum = -90, Maximum = 90)]
    public required IReadOnlyList<float> Above { get; init; }

    [DataValue("True when its right side looks different from its left one, so that the game must not mirror it.")]
    public bool? IsUneven { get; init; }

    [DataValue("True for something that turns a lot, such as an arm. The light then comes from the viewer, and not from above.")]
    public bool? IsLitFromFront { get; init; }

    [DataValue(
        "Balls at whose places the picture has no line at its edge, because another picture goes on there, such as at an elbow: forward, up, to the right, "
            + "and from the middle to the edge.")]
    public IReadOnlyList<IReadOnlyList<float>>? OpenAt { get; init; }
}

/// <summary>How dark lines look.</summary>
internal sealed record CartoonLines
{
    [DataValue("Their color.")]
    public required Color Color { get; init; }

    [DataValue("How many pixels wide the line around the whole figure is.", Minimum = 0, Maximum = 20)]
    public required float Outside { get; init; }

    [DataValue("How many pixels wide the lines between the parts and at the edge of each picture are.", Minimum = 0, Maximum = 20)]
    public required float Inside { get; init; }

    [DataValue("How much deeper a part must be than what is in front of it for a line between them, when both are one part.", Minimum = 0.1, Maximum = 1000)]
    public required float DepthForLine { get; init; }
}

/// <summary>Where the light comes from, and which part of a surface gets which tone.</summary>
internal sealed record CartoonLight
{
    [DataValue("Where the light comes from, as seen in the picture: up, and toward the viewer. It never comes from the side, or mirrored pictures would look wrong.")]
    public required IReadOnlyList<float> From { get; init; }

    [DataValue("A surface that gets at least this much of the light shows the light tone.", Minimum = -1, Maximum = 2)]
    public required float LightFrom { get; init; }

    [DataValue("A surface that gets less than this shows the dark tone.", Minimum = -1, Maximum = 2)]
    public required float DarkBelow { get; init; }
}

/// <summary>Shapes that flow into each other and have one color.</summary>
internal sealed record CartoonPart
{
    [DataValue("The name of the color in colors.json.")]
    public required string Color { get; init; }

    [DataValue("How much lighter than usual it is, or darker below 0.", Minimum = -2, Maximum = 2)]
    public float? Lighter { get; init; }

    [DataValue("How far shapes that touch flow into each other.", Minimum = 0, Maximum = 50)]
    public float? Blend { get; init; }

    [DataValue("True for a part that the figure has on both sides, such as an arm. The file describes the one on its right.")]
    public bool? IsOnBothSides { get; init; }

    [DataValue("Parts with the same name here have no line between them. Left out, each part has its own.")]
    public string? JoinedWith { get; init; }

    [DataValue("Round shapes.")]
    public IReadOnlyList<CartoonBall>? Balls { get; init; }

    [DataValue("Round shapes that are cut out of the others, such as the hair in front of the face.")]
    public IReadOnlyList<CartoonBall>? Cuts { get; init; }

    [DataValue("Round sticks with corners, such as arms and strands of hair.")]
    public IReadOnlyList<CartoonStick>? Sticks { get; init; }

    [DataValue("Boxes with round edges.")]
    public IReadOnlyList<CartoonBox>? Boxes { get; init; }

    [DataValue("Flat pieces with any corners, such as the gable of a house.")]
    public IReadOnlyList<CartoonPlate>? Plates { get; init; }

    [DataValue("Round shapes with a flat lower and upper end, such as a barrel.")]
    public IReadOnlyList<CartoonDrum>? Drums { get; init; }

    [DataValue("How the whole part is repeated, such as one tile of a roof. Left out, it is there once.")]
    public CartoonCopies? Copies { get; init; }

    [DataValue("Only what is inside this box is there, such as the tiles up to the edge of a roof. Left out, nothing is cut off.")]
    public CartoonBox? Within { get; init; }

    [DataValue("Flat colors on its surface, such as eyes. Later ones cover earlier ones.")]
    public IReadOnlyList<CartoonMark>? Marks { get; init; }
}

/// <summary>A ball that can be longer in one direction.</summary>
internal sealed record CartoonBall
{
    [DataValue("Its middle: forward, up and to the figure's right.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("From its middle to its edge: forward, up and to the figure's right.")]
    public required IReadOnlyList<float> Size { get; init; }

    [DataValue("How it is turned, in degrees: its front up, its right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turned { get; init; }
}

/// <summary>A round stick that gets thicker and thinner.</summary>
internal sealed record CartoonStick
{
    [DataValue("Its corners: forward, up and to the figure's right.")]
    public required IReadOnlyList<IReadOnlyList<float>> Points { get; init; }

    [DataValue("From its middle to its edge at each corner.")]
    public required IReadOnlyList<float> Thickness { get; init; }
}

/// <summary>A box with round edges.</summary>
internal sealed record CartoonBox
{
    [DataValue("Its middle: forward, up and to the figure's right.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("From its middle to its sides: forward, up and to the figure's right.")]
    public required IReadOnlyList<float> Size { get; init; }

    [DataValue("How round its edges are.", Minimum = 0, Maximum = 100)]
    public required float Roundness { get; init; }

    [DataValue("How it is turned, in degrees: its front up, its right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turned { get; init; }
}

/// <summary>A flat piece with any corners and one thickness.</summary>
internal sealed record CartoonPlate
{
    [DataValue("From where its corners are seen: 'fromTheFront', 'fromTheSide' or 'fromAbove'.")]
    public required CartoonPlateSide Seen { get; init; }

    [DataValue(
        "Its corners in the order around it, with two numbers each: to the right and up from the front, forward and up from the side, and to the right and "
            + "forward from above.")]
    public required IReadOnlyList<IReadOnlyList<float>> Corners { get; init; }

    [DataValue("Where its thickness begins, in the direction in which it is seen: forward, to the right, or up.")]
    public required float From { get; init; }

    [DataValue("Where its thickness ends. It is more than 'from'.")]
    public required float To { get; init; }

    [DataValue("How round its edges are. Left out, they are sharp.", Minimum = 0, Maximum = 100)]
    public float? Roundness { get; init; }
}

/// <summary>From where the corners of a flat piece are seen.</summary>
[JsonConverter(typeof(DataEnumConverter<CartoonPlateSide>))]
internal enum CartoonPlateSide
{
    FromTheFront,
    FromTheSide,
    FromAbove,
}

/// <summary>A round shape with a flat lower and upper end.</summary>
internal sealed record CartoonDrum
{
    [DataValue("The middle of its lower end: forward, up and to the figure's right.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("How high it is.", Minimum = 0.1, Maximum = 1000)]
    public required float Height { get; init; }

    [DataValue("From its middle to its edge at the lower end.", Minimum = 0, Maximum = 1000)]
    public required float Below { get; init; }

    [DataValue("The same at the upper end. Left out, it is as wide as below.", Minimum = 0, Maximum = 1000)]
    public float? Above { get; init; }

    [DataValue("How round its edges are.", Minimum = 0, Maximum = 100)]
    public required float Roundness { get; init; }

    [DataValue("How it is turned around the middle of its lower end, in degrees: its front up, its right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turned { get; init; }
}

/// <summary>How a part is repeated.</summary>
internal sealed record CartoonCopies
{
    [DataValue("The rows of copies. The second one repeats the first row, and so on, so two of them make a field.")]
    public required IReadOnlyList<CartoonCopyRow> Rows { get; init; }

    [DataValue("True when each copy has a dark line around it, such as the stones of a wall. Left out, they look like one piece.")]
    public bool? HaveLines { get; init; }

    [DataValue("How much lighter or darker a copy can be by chance. Left out, all are the same.", Minimum = 0, Maximum = 2)]
    public float? UnevenLight { get; init; }

    [DataValue("How far a copy can be away from its place by chance: forward, up and to the right. Left out, all are in their places.")]
    public IReadOnlyList<float>? UnevenPlace { get; init; }
}

/// <summary>One row of copies.</summary>
internal sealed record CartoonCopyRow
{
    [DataValue("How many there are, with the first one.", Minimum = 1, Maximum = 1000)]
    public required int Count { get; init; }

    [DataValue("The way from each to the next: forward, up and to the figure's right. Left out, they are in one place.")]
    public IReadOnlyList<float>? Step { get; init; }

    [DataValue("How far every second one is moved besides, such as in a wall of bricks. Left out, none is.")]
    public IReadOnlyList<float>? EverySecond { get; init; }

    [DataValue("How far each is turned further around the upright line through the middle of the file, in degrees. Left out, none is.", Minimum = -360, Maximum = 360)]
    public float? Turn { get; init; }
}

/// <summary>A flat color on a surface. It is laid on from the front, or from the back, as if with a stencil.</summary>
internal sealed record CartoonMark
{
    [DataValue("The name of the color in colors.json.")]
    public required string Color { get; init; }

    [DataValue("Which tone of the color it has everywhere.")]
    public required CartoonTone Tone { get; init; }

    [DataValue("Its middle: up, and to the figure's right. For a round mark.")]
    public IReadOnlyList<float>? At { get; init; }

    [DataValue("From its middle to its edge: up, and to the side. For a round mark.")]
    public IReadOnlyList<float>? Size { get; init; }

    [DataValue("The corners of a line: up, and to the figure's right each. For a mark that is a line.")]
    public IReadOnlyList<IReadOnlyList<float>>? Line { get; init; }

    [DataValue("How wide the line is from its middle to its edge.", Minimum = 0.05, Maximum = 50)]
    public float? Thickness { get; init; }

    [DataValue("True for a mark that is on both sides, such as an eye. The file describes the one on the figure's right.")]
    public bool? IsOnBothSides { get; init; }

    [DataValue("True for a mark on the back.")]
    public bool? IsOnBack { get; init; }
}

/// <summary>The tones of a color.</summary>
[JsonConverter(typeof(DataEnumConverter<CartoonTone>))]
internal enum CartoonTone
{
    Dark,
    Middle,
    Light,
}

/// <summary>The contents of <c>colors.json</c>.</summary>
internal sealed record CartoonColorsFile
{
    public const string FileName = "colors.json";

    public static DataFormat<CartoonColorsFile> Format { get; } = new(
        "colors", version: 1, "The colors of the figures, for the art program.", CartoonJson.Default.CartoonColorsFile);

    [DataValue("Each color with its three tones.")]
    public required IReadOnlyDictionary<string, CartoonColor> Colors { get; init; }
}

/// <summary>A color in three tones. Two of them can be the same.</summary>
internal sealed record CartoonColor
{
    [DataValue("Where little light falls.")]
    public required Color Dark { get; init; }

    [DataValue("Most of the surface.")]
    public required Color Middle { get; init; }

    [DataValue("Where most of the light falls.")]
    public required Color Light { get; init; }

    /// <summary>Gives the color of a tone.</summary>
    public Color Get(CartoonTone tone)
    {
        return tone switch
        {
            CartoonTone.Dark => Dark,
            CartoonTone.Light => Light,
            _ => Middle,
        };
    }
}

/// <summary>The code that .NET generates for reading and writing these files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CartoonFigureFile))]
[JsonSerializable(typeof(CartoonColorsFile))]
[JsonSerializable(typeof(CartoonMotionsFile))]
[JsonSerializable(typeof(JointedFigureFile))]
internal sealed partial class CartoonJson : JsonSerializerContext;
