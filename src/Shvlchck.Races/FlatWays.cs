// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.Races;

/// <summary>
/// Calculations with ways seen from above. They are written out, because the ready ones of .NET may round differently on another kind of
/// computer, and the same race must end the same way everywhere.
/// </summary>
internal static class FlatWays
{
    /// <summary>How far a way goes in a flat direction with the length 1.</summary>
    public static float GetShare(Vector3 way, Vector3 direction)
    {
        return (way.X * direction.X) + (way.Z * direction.Z);
    }

    public static float GetLength(Vector3 way)
    {
        return MathF.Sqrt(GetShare(way, way));
    }

    /// <summary>The same direction without its height and with the length 1, or the other one when it points straight up or down.</summary>
    public static Vector3 Flatten(Vector3 way, Vector3 otherwise)
    {
        float length = GetLength(way);
        return length > 0.0001f ? new Vector3(way.X / length, 0f, way.Z / length) : otherwise;
    }

    /// <summary>The direction to the right of a flat one.</summary>
    public static Vector3 GetRight(Vector3 forward)
    {
        return new Vector3(-forward.Z, 0f, forward.X);
    }
}
