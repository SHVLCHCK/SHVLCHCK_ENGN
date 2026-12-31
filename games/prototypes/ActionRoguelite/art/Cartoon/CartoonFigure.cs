// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Art.Cartoon;

/// <summary>A figure from a file, ready to be drawn. Parts that it has on both sides are here twice.</summary>
internal sealed class CartoonFigure
{
    public const string ErrorCode = "CARTOON1";

    private const int NumbersOfAPlace = 3;

    private CartoonFigure(CartoonFigureFile file, IReadOnlyList<SolidCartoonPart> parts)
    {
        File = file;
        Parts = parts;
        Bounds = parts.Select(part => part.Shape.Bounds).Aggregate((all, next) => all.Hold(next));
    }

    public CartoonFigureFile File { get; }

    public IReadOnlyList<SolidCartoonPart> Parts { get; }

    public Sphere Bounds { get; }

    /// <summary>Reads a figure.</summary>
    /// <param name="data">The folder with the text files.</param>
    /// <param name="fileName">The file of the figure.</param>
    /// <param name="colors">The colors that its parts can have.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static CartoonFigure Load(GameData data, string fileName, CartoonColorsFile colors)
    {
        CartoonFigureFile file = data.Read(fileName, CartoonFigureFile.Format);
        List<string> joints = [];
        List<SolidCartoonPart> parts = [];

        try
        {
            foreach ((string name, CartoonPart part) in file.Parts)
            {
                parts.Add(CreatePart(name, part, colors, joints, isOnLeft: false));

                if (part.IsOnBothSides == true)
                {
                    parts.Add(CreatePart(name, part, colors, joints, isOnLeft: true));
                }
            }

            if (parts.Count == 0 || file.Sides.Count == 0)
            {
                throw new ArtFileException("It needs at least one part and one side.");
            }

            return new CartoonFigure(file, parts);
        }
        catch (ArtFileException exception)
        {
            throw new ShvlchckException(ErrorCode, $"{fileName}: {exception.Message}");
        }
    }

    private static SolidCartoonPart CreatePart(string name, CartoonPart part, CartoonColorsFile colors, List<string> joints, bool isOnLeft)
    {
        List<IRoundShape> shapes =
        [
            .. (part.Balls ?? []).Select(ball => CreateBall(ball, isOnLeft)),
            .. (part.Sticks ?? []).SelectMany(stick => CreateStick(stick, isOnLeft)),
            .. (part.Boxes ?? []).Select(box => CreateBox(box, isOnLeft)),
        ];

        if (shapes.Count == 0)
        {
            throw new ArtFileException($"The part '{name}' has no balls, sticks or boxes.");
        }

        IRoundShape[] cuts = [.. (part.Cuts ?? []).Select(ball => CreateBall(ball, isOnLeft))];

        return new SolidCartoonPart(
            new BlendedShape(shapes, cuts, part.Blend ?? 0f),
            FindColor(colors, part.Color),
            part.Lighter ?? 0f,
            FindJoint(joints, part.JoinedWith ?? (isOnLeft ? $"{name}, left" : name)),
            [.. (part.Marks ?? []).SelectMany(mark => CreateMarks(mark, colors, isOnLeft))]);
    }

    private static int FindJoint(List<string> joints, string name)
    {
        if (!joints.Contains(name))
        {
            joints.Add(name);
        }

        return joints.IndexOf(name);
    }

    private static CartoonColor FindColor(CartoonColorsFile colors, string name)
    {
        return colors.Colors.TryGetValue(name, out CartoonColor? color)
            ? color
            : throw new ArtFileException($"There is no color '{name}' in {CartoonColorsFile.FileName}.");
    }

    private static StretchedBall CreateBall(CartoonBall ball, bool isOnLeft)
    {
        return new StretchedBall(ReadPlace(ball.At, isOnLeft), ReadPlace(ball.Size, isOnLeft: false), ReadTurn(ball.Turned, isOnLeft));
    }

    private static RoundBox CreateBox(CartoonBox box, bool isOnLeft)
    {
        return new RoundBox(
            ReadPlace(box.At, isOnLeft), ReadPlace(box.Size, isOnLeft: false), box.Roundness, ReadTurn(box.Turned, isOnLeft));
    }

    private static IEnumerable<IRoundShape> CreateStick(CartoonStick stick, bool isOnLeft)
    {
        if (stick.Points.Count < 2 || stick.Thickness.Count != stick.Points.Count)
        {
            throw new ArtFileException("A stick needs at least two points, and a thickness for each of them.");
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

    private static IEnumerable<SolidCartoonMark> CreateMarks(CartoonMark mark, CartoonColorsFile colors, bool isOnLeft)
    {
        Color color = FindColor(colors, mark.Color).Get(mark.Tone);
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

        throw new ArtFileException("A mark needs either 'at' and 'size' with two numbers each, or 'line' and 'thickness'.");
    }

    private static Vector3 ReadPlace(IReadOnlyList<float> numbers, bool isOnLeft)
    {
        if (numbers.Count != NumbersOfAPlace)
        {
            throw new ArtFileException($"A place needs three numbers, but one has {numbers.Count}.");
        }

        return new Vector3(numbers[0], numbers[1], isOnLeft ? -numbers[2] : numbers[2]);
    }

    private static Quaternion ReadTurn(IReadOnlyList<float>? degrees, bool isOnLeft)
    {
        if (degrees is null)
        {
            return Quaternion.Identity;
        }

        Vector3 turn = ReadPlace(degrees, isOnLeft: false);

        // In a mirror, only the turn that lifts the front stays the same.
        float mirrored = isOnLeft ? -1f : 1f;
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-turn.Z * mirrored))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, float.DegreesToRadians(turn.X))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-turn.Y * mirrored));
    }

    /// <summary>A mistake in a file, before it is known which one.</summary>
    private sealed class ArtFileException(string message) : Exception(message);
}

/// <summary>One part of a figure.</summary>
/// <param name="Shape">Its shape.</param>
/// <param name="Color">Its color.</param>
/// <param name="Lighter">How much lighter than usual it is.</param>
/// <param name="Joint">Parts with the same number have no line between them.</param>
/// <param name="Marks">The flat colors on its surface.</param>
internal sealed record SolidCartoonPart(
    IRoundShape Shape, CartoonColor Color, float Lighter, int Joint, IReadOnlyList<SolidCartoonMark> Marks)
{
    /// <summary>Gives the color of a mark at a place of the surface, or null where there is none.</summary>
    /// <param name="place">The place.</param>
    /// <param name="normal">Which way the surface faces there.</param>
    public Color? FindMark(Vector3 place, Vector3 normal)
    {
        Vector3 onStencil = place with { X = 0f };

        for (int index = Marks.Count - 1; index >= 0; index--)
        {
            SolidCartoonMark mark = Marks[index];

            if (normal.X > 0f != mark.IsOnBack && mark.Stencil.GetDistance(onStencil) <= 0f)
            {
                return mark.Color;
            }
        }

        return null;
    }
}

/// <summary>A flat color on a part.</summary>
/// <param name="Stencil">Its shape. Only how it looks from the front counts.</param>
/// <param name="Color">Its color.</param>
/// <param name="IsOnBack">Whether it is laid on from behind.</param>
internal sealed record SolidCartoonMark(IRoundShape Stencil, Color Color, bool IsOnBack);
