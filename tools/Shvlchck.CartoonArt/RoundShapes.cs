// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.CartoonArt;

/// <summary>A shape in space that knows how far away its surface is. X points forward, Y up and Z to the figure's right.</summary>
internal interface IRoundShape
{
    /// <summary>A ball that holds all of the shape, so that a line of sight can skip shapes that are far away.</summary>
    Sphere Bounds { get; }

    /// <summary>About how far the surface is from a point. Below 0, the point is inside.</summary>
    float GetDistance(Vector3 point);
}

/// <summary>A plain ball.</summary>
internal readonly record struct Sphere(Vector3 Center, float Radius)
{
    public float GetDistance(Vector3 point)
    {
        return Vector3.Distance(point, Center) - Radius;
    }

    /// <summary>Gives a ball that holds both.</summary>
    public Sphere Hold(Sphere other)
    {
        float between = Vector3.Distance(Center, other.Center);

        if (between + other.Radius <= Radius)
        {
            return this;
        }

        if (between + Radius <= other.Radius)
        {
            return other;
        }

        float radius = (between + Radius + other.Radius) / 2f;
        return new Sphere(Vector3.Lerp(Center, other.Center, (radius - Radius) / between), radius);
    }
}

/// <summary>A ball that can be longer in one direction.</summary>
internal sealed class StretchedBall(Vector3 center, Vector3 size, Quaternion turn) : IRoundShape
{
    private readonly Quaternion back = Quaternion.Conjugate(turn);

    public Sphere Bounds { get; } = new(center, MathF.Max(size.X, MathF.Max(size.Y, size.Z)));

    public float GetDistance(Vector3 point)
    {
        Vector3 inside = Vector3.Transform(point - center, back);
        float share = (inside / size).Length();
        float slope = (inside / (size * size)).Length();

        // In the very middle there is no way out that is better than others.
        return slope < 0.00001f ? -MathF.Min(size.X, MathF.Min(size.Y, size.Z)) : share * (share - 1f) / slope;
    }
}

/// <summary>A round piece between two places, with its own thickness at each end.</summary>
internal sealed class RoundPiece(Vector3 start, Vector3 end, float startThickness, float endThickness) : IRoundShape
{
    private readonly Vector3 way = end - start;

    public Sphere Bounds { get; } = new Sphere(start, startThickness).Hold(new Sphere(end, endThickness));

    public float GetDistance(Vector3 point)
    {
        float along = Math.Clamp(Vector3.Dot(point - start, way) / MathF.Max(way.LengthSquared(), 0.00001f), 0f, 1f);
        return Vector3.Distance(point, start + (way * along)) - float.Lerp(startThickness, endThickness, along);
    }
}

/// <summary>A box with round edges.</summary>
internal sealed class RoundBox(Vector3 center, Vector3 size, float roundness, Quaternion turn) : IRoundShape
{
    private readonly Quaternion back = Quaternion.Conjugate(turn);
    private readonly Vector3 core = Vector3.Max(size - new Vector3(roundness), Vector3.Zero);

    public Sphere Bounds { get; } = new(center, size.Length());

    public float GetDistance(Vector3 point)
    {
        Vector3 outside = Vector3.Abs(Vector3.Transform(point - center, back)) - core;
        float within = MathF.Min(MathF.Max(outside.X, MathF.Max(outside.Y, outside.Z)), 0f);
        return Vector3.Max(outside, Vector3.Zero).Length() + within - roundness;
    }
}

/// <summary>Shapes that flow into each other where they touch, without what is cut out of them.</summary>
internal sealed class BlendedShape(IRoundShape[] shapes, IRoundShape[] cuts, float blend) : IRoundShape
{
    // Plain arrays, because this is asked many millions of times for one picture.
    public Sphere Bounds { get; } = FindBounds(shapes, blend);

    public float GetDistance(Vector3 point)
    {
        float distance = shapes[0].GetDistance(point);

        for (int index = 1; index < shapes.Length; index++)
        {
            distance = Blend(distance, shapes[index].GetDistance(point));
        }

        foreach (IRoundShape cut in cuts)
        {
            distance = MathF.Max(distance, -cut.GetDistance(point));
        }

        return distance;
    }

    /// <summary>Where shapes flow into each other, the surface is up to a quarter of the blend farther out.</summary>
    private static Sphere FindBounds(IReadOnlyList<IRoundShape> shapes, float blend)
    {
        Sphere all = shapes.Select(shape => shape.Bounds).Aggregate((held, next) => held.Hold(next));
        return all with { Radius = all.Radius + (blend / 4f) };
    }

    /// <summary>The nearer of the two, and a little nearer than both where they are about as far away.</summary>
    private float Blend(float first, float second)
    {
        float closeness = blend <= 0f ? 0f : MathF.Max(blend - MathF.Abs(first - second), 0f) / blend;
        return MathF.Min(first, second) - (closeness * closeness * blend / 4f);
    }
}
