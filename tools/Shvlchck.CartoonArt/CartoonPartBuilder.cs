// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt;

/// <summary>Makes the shapes of a file ready to be drawn. One is for everything that is drawn together.</summary>
/// <param name="colors">The colors that parts can have.</param>
/// <param name="staysWhole">Whether the shapes of a part stay together, as in all figures. Apart they are drawn faster, but not the same to the last pixel.</param>
internal sealed class CartoonPartBuilder(CartoonColorsFile colors, bool staysWhole)
{
    private const int NumbersOfAPlace = 3;

    private readonly List<string> joints = [];

    /// <summary>Makes one part, or several when it has copies.</summary>
    /// <param name="name">Its name in the file.</param>
    /// <param name="part">What the file says about it.</param>
    /// <param name="isOnLeft">Whether it is the mirrored one of two, such as a left arm.</param>
    /// <param name="place">Which one it is when the same part is at several places. Only copies with lines need it, because one of another place has a line too.</param>
    /// <exception cref="CartoonFileException">Thrown when it has a mistake.</exception>
    public IEnumerable<SolidCartoonPart> Create(string name, CartoonPart part, bool isOnLeft = false, string place = "")
    {
        string joint = part.JoinedWith ?? (isOnLeft ? $"{name}, left" : name);
        SolidCartoonMark[] marks = [.. (part.Marks ?? []).SelectMany(mark => CreateMarks(mark, isOnLeft))];
        IEnumerable<SolidCartoonPart> first = CreateShapes(name, part, isOnLeft)
            .Select(shape => new SolidCartoonPart(shape, FindColor(part.Color), part.Lighter ?? 0f, FindJoint(joint), marks));

        return first
            .SelectMany(shape => part.Copies is null
                ? [shape]
                : CartoonCopying.Copy(shape, name, part.Copies, isOnLeft, copy => FindJoint($"{joint}, {copy}, {place}")))
            .Select(copy => part.Within is CartoonBox box ? copy with { Shape = new CutShape(copy.Shape, CreateBox(box, isOnLeft)) } : copy);
    }

    /// <summary>Reads three numbers.</summary>
    /// <exception cref="CartoonFileException">Thrown when there are more or less.</exception>
    public static Vector3 ReadPlace(IReadOnlyList<float> numbers, bool isOnLeft = false)
    {
        if (numbers.Count != NumbersOfAPlace)
        {
            throw new CartoonFileException($"A place needs three numbers, but one has {numbers.Count}.");
        }

        return new Vector3(numbers[0], numbers[1], isOnLeft ? -numbers[2] : numbers[2]);
    }

    /// <summary>Shapes that do not flow into each other can be alone, because a line of sight skips small ones faster.</summary>
    private IEnumerable<IRoundShape> CreateShapes(string name, CartoonPart part, bool isOnLeft)
    {
        List<IRoundShape> shapes =
        [
            .. (part.Balls ?? []).Select(ball => CreateBall(ball, isOnLeft)),
            .. (part.Sticks ?? []).SelectMany(stick => CreateStick(stick, isOnLeft)),
            .. (part.Boxes ?? []).Select(box => CreateBox(box, isOnLeft)),
            .. (part.Plates ?? []).Select(plate => CreatePlate(plate, isOnLeft)),
            .. (part.Drums ?? []).Select(drum => CreateDrum(drum, isOnLeft)),
        ];

        if (shapes.Count == 0)
        {
            throw new CartoonFileException($"The part '{name}' has no balls, sticks, boxes, plates or drums.");
        }

        return staysWhole || part.Blend > 0f || part.Cuts is not null
            ? [new BlendedShape([.. shapes], [.. (part.Cuts ?? []).Select(ball => CreateBall(ball, isOnLeft))], part.Blend ?? 0f)]
            : shapes;
    }

    private int FindJoint(string name)
    {
        if (!joints.Contains(name))
        {
            joints.Add(name);
        }

        return joints.IndexOf(name);
    }

    private CartoonColor FindColor(string name)
    {
        return colors.Colors.TryGetValue(name, out CartoonColor? color)
            ? color
            : throw new CartoonFileException($"There is no color '{name}' in {CartoonColorsFile.FileName}.");
    }

    private static StretchedBall CreateBall(CartoonBall ball, bool isOnLeft)
    {
        return new StretchedBall(ReadPlace(ball.At, isOnLeft), ReadPlace(ball.Size), ReadTurn(ball.Turned, isOnLeft));
    }

    private static RoundBox CreateBox(CartoonBox box, bool isOnLeft)
    {
        return new RoundBox(ReadPlace(box.At, isOnLeft), ReadPlace(box.Size), box.Roundness, ReadTurn(box.Turned, isOnLeft));
    }

    private static FlatPlate CreatePlate(CartoonPlate plate, bool isOnLeft)
    {
        if (plate.Corners.Count < 3 || plate.Corners.Any(corner => corner.Count != 2))
        {
            throw new CartoonFileException("A plate needs at least three corners with two numbers each.");
        }

        Vector2[] corners = [.. plate.Corners.Select(corner => new Vector2(corner[0], corner[1]))];

        if (!isOnLeft)
        {
            return new FlatPlate(corners, plate.Seen, plate.From, plate.To, plate.Roundness ?? 0f);
        }

        return plate.Seen == CartoonPlateSide.FromTheSide
            ? new FlatPlate(corners, plate.Seen, -plate.To, -plate.From, plate.Roundness ?? 0f)
            : new FlatPlate([.. corners.Select(corner => corner with { X = -corner.X })], plate.Seen, plate.From, plate.To, plate.Roundness ?? 0f);
    }

    private static RoundDrum CreateDrum(CartoonDrum drum, bool isOnLeft)
    {
        return new RoundDrum(ReadPlace(drum.At, isOnLeft), drum.Height, drum.Below, drum.Above ?? drum.Below, drum.Roundness, ReadTurn(drum.Turned, isOnLeft));
    }

    private static IEnumerable<IRoundShape> CreateStick(CartoonStick stick, bool isOnLeft)
    {
        if (stick.Points.Count < 2 || stick.Thickness.Count != stick.Points.Count)
        {
            throw new CartoonFileException("A stick needs at least two points, and a thickness for each of them.");
        }

        for (int index = 1; index < stick.Points.Count; index++)
        {
            yield return new RoundPiece(
                ReadPlace(stick.Points[index - 1], isOnLeft),
                ReadPlace(stick.Points[index], isOnLeft),
                stick.Thickness[index - 1],
                stick.Thickness[index]);
        }
    }

    private IEnumerable<SolidCartoonMark> CreateMarks(CartoonMark mark, bool isOnLeft)
    {
        Color color = FindColor(mark.Color).Get(mark.Tone);
        yield return new SolidCartoonMark(CreateStencil(mark, isOnLeft), color, mark.IsOnBack == true);

        if (mark.IsOnBothSides == true)
        {
            yield return new SolidCartoonMark(CreateStencil(mark, !isOnLeft), color, mark.IsOnBack == true);
        }
    }

    /// <summary>A mark is a flat shape. It is cut out of space along the way that the figure looks.</summary>
    private static IRoundShape CreateStencil(CartoonMark mark, bool isOnLeft)
    {
        if (mark is { At: [float up, float right], Size: [float height, float width], Line: null })
        {
            Vector3 place = ReadPlace([0f, up, right], isOnLeft);
            return new StretchedBall(place, new Vector3(1f, height, width), Quaternion.Identity);
        }

        if (mark is { Line.Count: >= 2, Thickness: float thickness, At: null })
        {
            CartoonStick stick = new()
            {
                Points = [.. mark.Line.Select(corner => (IReadOnlyList<float>)[0f, .. corner])],
                Thickness = [.. mark.Line.Select(_ => thickness)],
            };
            return new BlendedShape([.. CreateStick(stick, isOnLeft)], [], blend: 0f);
        }

        throw new CartoonFileException("A mark needs either 'at' and 'size' with two numbers each, or 'line' and 'thickness'.");
    }

    private static Quaternion ReadTurn(IReadOnlyList<float>? degrees, bool isOnLeft)
    {
        if (degrees is null)
        {
            return Quaternion.Identity;
        }

        Vector3 turn = ReadPlace(degrees);

        // In a mirror, only the turn that lifts the front stays the same.
        return Turn(isOnLeft ? new Vector3(turn.X, -turn.Y, -turn.Z) : turn);
    }

    /// <summary>Gives a turn from degrees: the front up, the right side up, and around itself to the right.</summary>
    internal static Quaternion Turn(Vector3 degrees)
    {
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-degrees.Z))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, float.DegreesToRadians(degrees.X))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-degrees.Y));
    }
}

/// <summary>A mistake in a file, before it is known which one.</summary>
internal sealed class CartoonFileException(string message) : Exception(message);
