// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Enemies;

/// <summary>Lengths and directions with only plain arithmetic and square roots, which have the same result on every computer.</summary>
internal static class Lengths
{
    public static float Get(Vector2 vector)
    {
        return MathF.Sqrt((vector.X * vector.X) + (vector.Y * vector.Y));
    }

    public static bool IsWithin(Vector2 vector, float length)
    {
        return (vector.X * vector.X) + (vector.Y * vector.Y) <= length * length;
    }

    /// <summary>Gives the same direction with a length of 1, or zero for zero.</summary>
    public static Vector2 GetDirection(Vector2 vector)
    {
        float length = Get(vector);
        return length > 0f ? vector / length : Vector2.Zero;
    }
}
