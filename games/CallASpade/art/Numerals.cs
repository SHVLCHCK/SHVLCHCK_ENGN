// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>The numbers from 0 to 9, drawn with one thick pen. All are 1 high and stand around 0, 0.</summary>
internal static class Numerals
{
    /// <summary>The width of a number between the middles of its lines, compared with its height.</summary>
    private const float Width = 0.5f;

    private const int ArcPieces = 24;

    /// <summary>Makes a number.</summary>
    /// <param name="number">The number, from 0 to 9.</param>
    /// <param name="thickness">How thick the pen is, compared with the height.</param>
    public static Shape Create(int number, float thickness)
    {
        // The pen goes around in a box that is 1 by 1. X goes right and Y goes down.
        Vector2[][] lines = number switch
        {
            0 => [Arc(0.5f, 0.5f, 0.5f, 0.5f, 0f, 360f)],
            1 => [[new(0.14f, 0.24f), new(0.56f, 0f), new(0.56f, 1f)], [new(0.14f, 1f), new(0.98f, 1f)]],
            2 => [[.. Arc(0.5f, 0.29f, 0.46f, 0.29f, 190f, 400f), new(0.02f, 1f), new(1f, 1f)]],
            3 => [Arc(0.46f, 0.26f, 0.42f, 0.26f, 205f, 450f), Arc(0.46f, 0.74f, 0.5f, 0.26f, 270f, 515f)],
            4 => [[new(0.74f, 1f), new(0.74f, 0f), new(0f, 0.7f), new(1f, 0.7f)]],
            5 => [[new(0.92f, 0f), new(0.16f, 0f), new(0.1f, 0.46f), .. Arc(0.48f, 0.69f, 0.48f, 0.31f, 225f, 510f)]],
            6 => [Arc(0.5f, 0.7f, 0.48f, 0.3f, 0f, 360f), Curve(new(0.78f, 0f), new(0.02f, 0.3f), new(0.02f, 0.7f))],
            7 => [[new(0f, 0f), new(1f, 0f), new(0.34f, 1f)]],
            8 => [Arc(0.5f, 0.25f, 0.4f, 0.25f, 0f, 360f), Arc(0.5f, 0.74f, 0.5f, 0.26f, 0f, 360f)],
            9 => [Arc(0.5f, 0.3f, 0.48f, 0.3f, 0f, 360f), Curve(new(0.22f, 1f), new(0.98f, 0.7f), new(0.98f, 0.3f))],
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, "There are only the numbers from 0 to 9."),
        };

        float height = 1f - thickness;
        return Shapes.Together(
            [.. lines.Select(line => Shapes.Line(thickness, [.. line.Select(place => (place - new Vector2(0.5f)) * new Vector2(Width, height))]))]);
    }

    /// <summary>Makes a part of an ellipse. The angle 0 is at the right, and 90 is at the bottom.</summary>
    private static Vector2[] Arc(float x, float y, float radiusX, float radiusY, float from, float to)
    {
        return
        [
            .. Enumerable.Range(0, ArcPieces + 1).Select(piece =>
            {
                (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(float.Lerp(from, to, (float)piece / ArcPieces)));
                return new Vector2(x + (cosine * radiusX), y + (sine * radiusY));
            }),
        ];
    }

    /// <summary>Makes a bow that leaves its first point toward the second one and ends at the third.</summary>
    private static Vector2[] Curve(Vector2 from, Vector2 bend, Vector2 to)
    {
        return
        [
            .. Enumerable.Range(0, ArcPieces + 1).Select(piece =>
            {
                float share = (float)piece / ArcPieces;
                return Vector2.Lerp(Vector2.Lerp(from, bend, share), Vector2.Lerp(bend, to, share), share);
            }),
        ];
    }
}
