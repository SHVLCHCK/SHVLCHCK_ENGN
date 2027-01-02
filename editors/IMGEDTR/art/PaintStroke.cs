// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Editors.IMGEDTR.Art;

/// <summary>A wide stroke of a brush with several colors beside each other, along a curve with four points.</summary>
/// <param name="colors">The colors, from one side to the other.</param>
/// <param name="width">How wide all of them are together.</param>
/// <param name="points">The beginning, two points that pull the curve, and the end.</param>
internal sealed class PaintStroke(Color[] colors, float width, Vector2[] points)
{
    private const int Pieces = 60;

    private readonly Vector2[] line = [.. Enumerable.Range(0, Pieces + 1).Select(piece => FindOnCurve(points, piece / (float)Pieces))];

    /// <summary>Gives the color at a place, which is see-through beside the stroke.</summary>
    public Color GetColor(Vector2 place)
    {
        (float aside, float along) = Measure(place);
        float half = width / 2f;

        // The hairs of the brush leave fine lines, and a rough edge.
        float hairs = MathF.Sin(aside * 2.7f) + MathF.Sin((aside * 6.1f) + (along * 3f));
        float edge = half - 1f + (0.6f * MathF.Sin((along * 90f) + aside));

        if (MathF.Abs(aside) > edge)
        {
            return default;
        }

        int index = Math.Clamp((int)((aside + half) / width * colors.Length), 0, colors.Length - 1);
        Color color = colors[index];
        return hairs > 0f ? Color.Blend(color, Color.White, hairs * 0.07f) : Color.Blend(color, Color.Black, -hairs * 0.09f);
    }

    private static Vector2 FindOnCurve(Vector2[] points, float share)
    {
        float rest = 1f - share;
        return (points[0] * (rest * rest * rest)) + (points[1] * (3f * rest * rest * share)) + (points[2] * (3f * rest * share * share))
            + (points[3] * (share * share * share));
    }

    /// <summary>Finds how far to the side of the curve a place is, and how far along it, from 0 to 1.</summary>
    private (float Aside, float Along) Measure(Vector2 place)
    {
        (float Aside, float Along) nearest = (float.MaxValue, 0f);

        for (int index = 0; index < Pieces; index++)
        {
            Vector2 way = line[index + 1] - line[index];
            Vector2 from = place - line[index];
            float share = Math.Clamp(Vector2.Dot(from, way) / way.LengthSquared(), 0f, 1f);
            float distance = Vector2.Distance(from, way * share);

            if (distance < MathF.Abs(nearest.Aside))
            {
                float side = (way.X * from.Y) - (way.Y * from.X);
                nearest = (side < 0f ? -distance : distance, (index + share) / Pieces);
            }
        }

        return nearest;
    }
}
