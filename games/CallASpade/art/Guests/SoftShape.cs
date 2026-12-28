// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Art.Guests;

/// <summary>What a round shape is like at one place.</summary>
/// <param name="Distance">How far the place is from the edge: below 0 inside, and above 0 outside.</param>
/// <param name="Slope">Which way the surface leans there: 0 faces the viewer, and a length of 1 is the edge.</param>
internal readonly record struct SurfacePoint(float Distance, Vector2 Slope);

/// <summary>A round shape. X goes right and Y goes up.</summary>
internal delegate SurfacePoint SoftShape(Vector2 place);

/// <summary>Round shapes, from which the guests are put together.</summary>
internal static class SoftShapes
{
    /// <summary>A ball that can be pressed flat and turned.</summary>
    /// <param name="x">Its middle.</param>
    /// <param name="y">Its middle.</param>
    /// <param name="radiusX">Half of its width.</param>
    /// <param name="radiusY">Half of its height.</param>
    /// <param name="degrees">How far it is turned counterclockwise.</param>
    public static SoftShape Ball(float x, float y, float radiusX, float radiusY, float degrees = 0f)
    {
        Vector2 center = new(x, y);
        Vector2 radius = new(radiusX, radiusY);
        Matrix3x2 turn = Matrix3x2.CreateRotation(-float.DegreesToRadians(degrees));
        Matrix3x2 turnBack = Matrix3x2.CreateRotation(float.DegreesToRadians(degrees));
        return place =>
        {
            Vector2 share = Vector2.Transform(place - center, turn) / radius;
            return new SurfacePoint((share.Length() - 1f) * MathF.Min(radiusX, radiusY), Vector2.Transform(Limit(share), turnBack));
        };
    }

    /// <summary>A stick with round ends, which can be thicker at one end.</summary>
    public static SoftShape Stick(float fromX, float fromY, float toX, float toY, float fromRadius, float toRadius)
    {
        Vector2 from = new(fromX, fromY);
        Vector2 way = new Vector2(toX, toY) - from;
        return place =>
        {
            float share = Math.Clamp(Vector2.Dot(place - from, way) / way.LengthSquared(), 0f, 1f);
            float radius = float.Lerp(fromRadius, toRadius, share);
            Vector2 beside = place - (from + (way * share));
            return new SurfacePoint(beside.Length() - radius, Limit(beside / radius));
        };
    }

    /// <summary>The same shape on the left and on the right.</summary>
    public static SoftShape[] Both(Func<float, SoftShape> create)
    {
        return [create(-1f), create(1f)];
    }

    private static Vector2 Limit(Vector2 slope)
    {
        float length = slope.Length();
        return length > 1f ? slope / length : slope;
    }
}
