// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.JointedFigures;

/// <summary>Places and turns of a figure, whose X points forward, Y up and Z to its right.</summary>
internal static class FigureSpace
{
    /// <summary>Gives a turn from degrees: the front up, the right side up, and around itself to the right.</summary>
    public static Quaternion Turn(Vector3 degrees)
    {
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-degrees.Z))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, float.DegreesToRadians(degrees.X))
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-degrees.Y));
    }

    /// <summary>Turns something so that its top points along a way, and its front as far as possible to another.</summary>
    /// <param name="up">Where the top points. Its length is 1.</param>
    /// <param name="front">About where the front points.</param>
    public static Quaternion TurnUpTo(Vector3 up, Vector3 front)
    {
        Vector3 level = front - (up * Vector3.Dot(front, up));

        if (level.LengthSquared() < 0.000001f)
        {
            Vector3 other = MathF.Abs(up.X) < 0.9f ? Vector3.UnitX : Vector3.UnitZ;
            level = other - (up * Vector3.Dot(other, up));
        }

        Vector3 forward = Vector3.Normalize(level);
        Vector3 right = Vector3.Cross(forward, up);
        return Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            forward.X, forward.Y, forward.Z, 0f,
            up.X, up.Y, up.Z, 0f,
            right.X, right.Y, right.Z, 0f,
            0f, 0f, 0f, 1f));
    }

    /// <summary>Gives the shortest turn from one direction to another, but not more than a limit. Both have a length of 1.</summary>
    public static Quaternion TurnBetween(Vector3 from, Vector3 to, float mostRadians)
    {
        Vector3 axis = Vector3.Cross(from, to);
        float length = axis.Length();

        if (length < 0.0001f)
        {
            return Quaternion.Identity;
        }

        float angle = MathF.Atan2(length, Vector3.Dot(from, to));
        return Quaternion.CreateFromAxisAngle(axis / length, MathF.Min(angle, mostRadians));
    }
}
