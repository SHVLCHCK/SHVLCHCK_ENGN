// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>
/// Says how far a point is from the edge of a shape: below 0 inside, and above 0 outside. X goes right and Y goes down.
/// </summary>
internal delegate float Shape(Vector2 point);

/// <summary>Simple shapes, which together make every picture.</summary>
internal static class Shapes
{
    /// <summary>A circle that can be pressed flat or narrow. Then its distance is not exact, but close enough for a smooth edge.</summary>
    public static Shape Ellipse(float x, float y, float radiusX, float radiusY)
    {
        Vector2 center = new(x, y);
        Vector2 radius = new(radiusX, radiusY);
        return point => (((point - center) / radius).Length() - 1f) * MathF.Min(radiusX, radiusY);
    }

    /// <summary>A rectangle with round corners.</summary>
    public static Shape Box(float left, float top, float width, float height, float cornerRadius = 0f)
    {
        Vector2 half = new(width / 2f, height / 2f);
        Vector2 center = new Vector2(left, top) + half;
        return point =>
        {
            Vector2 beyond = Vector2.Abs(point - center) - half + new Vector2(cornerRadius);
            return Vector2.Max(beyond, Vector2.Zero).Length() + MathF.Min(MathF.Max(beyond.X, beyond.Y), 0f) - cornerRadius;
        };
    }

    /// <summary>A thick line with round ends through several points.</summary>
    public static Shape Line(float thickness, params Vector2[] places)
    {
        return point =>
        {
            float distance = float.MaxValue;

            for (int index = 1; index < places.Length; index++)
            {
                distance = MathF.Min(distance, GetDistanceToLine(point, places[index - 1], places[index]));
            }

            return distance - (thickness / 2f);
        };
    }

    /// <summary>A shape with straight sides between corners.</summary>
    public static Shape Polygon(params Vector2[] corners)
    {
        return point =>
        {
            float distance = float.MaxValue;
            bool isInside = false;

            for (int index = 0; index < corners.Length; index++)
            {
                Vector2 from = corners[index];
                Vector2 to = corners[(index + 1) % corners.Length];
                distance = MathF.Min(distance, GetDistanceToLine(point, from, to));

                // A line to the left of a point inside crosses the sides an odd number of times.
                bool isBetween = (from.Y > point.Y) != (to.Y > point.Y);

                if (isBetween && point.X < from.X + ((to.X - from.X) * (point.Y - from.Y) / (to.Y - from.Y)))
                {
                    isInside = !isInside;
                }
            }

            return isInside ? -distance : distance;
        };
    }

    /// <summary>Several shapes as one, without edges between them.</summary>
    public static Shape Together(params Shape[] shapes)
    {
        return point => shapes.Min(shape => shape(point));
    }

    /// <summary>Only the part of a shape that is also in another one.</summary>
    public static Shape Inside(Shape shape, Shape other)
    {
        return point => MathF.Max(shape(point), other(point));
    }

    /// <summary>A shape that reaches farther on all sides.</summary>
    public static Shape Grow(Shape shape, float distance)
    {
        return point => shape(point) - distance;
    }

    /// <summary>Only the edge of a shape, as a line.</summary>
    public static Shape Outline(Shape shape, float thickness)
    {
        return point => MathF.Abs(shape(point)) - (thickness / 2f);
    }

    /// <summary>A shape that was drawn around 0, 0 with a size of 1, at another place and in another size.</summary>
    public static Shape Place(Shape shape, float x, float y, float size)
    {
        return point => shape((point - new Vector2(x, y)) / size) * size;
    }

    private static float GetDistanceToLine(Vector2 point, Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        float length = way.LengthSquared();
        float share = length > 0f ? Math.Clamp(Vector2.Dot(point - from, way) / length, 0f, 1f) : 0f;
        return Vector2.Distance(point, from + (way * share));
    }
}
