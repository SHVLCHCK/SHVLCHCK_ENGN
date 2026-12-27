// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>
/// The few calculations with directions that a car needs. They are written out, because the ready ones of .NET may round
/// differently on another kind of computer, and the same drive must end in the same place everywhere.
/// </summary>
internal static class Directions
{
    public static float GetLength(Vector3 way)
    {
        return MathF.Sqrt(GetShare(way, way));
    }

    /// <summary>How far a way goes in a direction. The direction has the length 1.</summary>
    public static float GetShare(Vector3 way, Vector3 direction)
    {
        return (way.X * direction.X) + (way.Y * direction.Y) + (way.Z * direction.Z);
    }

    /// <summary>The direction that is square to both. Seen from its tip, the first turns counterclockwise to the second.</summary>
    public static Vector3 GetSquareTo(Vector3 first, Vector3 second)
    {
        return new Vector3(
            (first.Y * second.Z) - (first.Z * second.Y),
            (first.Z * second.X) - (first.X * second.Z),
            (first.X * second.Y) - (first.Y * second.X));
    }

    /// <summary>The same direction with the length 1, or null when it points nowhere.</summary>
    public static Vector3? Normalize(Vector3 way)
    {
        float length = GetLength(way);
        return length > 0.0001f ? way / length : null;
    }

    /// <summary>Lays a direction flat on a surface, with the length 1. It is null when the direction goes straight into it.</summary>
    public static Vector3? LayOn(Vector3 normal, Vector3 direction)
    {
        return Normalize(direction - (normal * GetShare(direction, normal)));
    }
}
