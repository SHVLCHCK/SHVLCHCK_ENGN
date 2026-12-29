// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The sides of what a picture shows, for leaving out what is far outside.</summary>
internal struct ViewLimits
{
    private const int SidesOfCamera = 6;

    /// <summary>A shadow also comes from what is nearer to the light than the picture of the shadows reaches, so the last side does not count.</summary>
    private const int SidesOfShadows = 5;

    private Sides sides;
    private int sideCount;

    /// <param name="worldToClip">What places things on the picture, for multiplying with a row vector on the left.</param>
    public static ViewLimits OfCamera(in Matrix4x4 worldToClip)
    {
        return From(worldToClip, SidesOfCamera);
    }

    /// <param name="worldToShadow">What places things on the picture of the shadows.</param>
    public static ViewLimits OfShadows(in Matrix4x4 worldToShadow)
    {
        return From(worldToShadow, SidesOfShadows);
    }

    /// <summary>Whether a ball could be on the picture. Near a corner, the answer can be yes when it is not.</summary>
    public readonly bool CanShow(Vector3 center, float radius)
    {
        for (int index = 0; index < sideCount; index++)
        {
            if (Vector4.Dot(sides[index], new Vector4(center, 1f)) < -radius)
            {
                return false;
            }
        }

        return true;
    }

    private static ViewLimits From(in Matrix4x4 matrix, int sideCount)
    {
        Vector4 x = new(matrix.M11, matrix.M21, matrix.M31, matrix.M41);
        Vector4 y = new(matrix.M12, matrix.M22, matrix.M32, matrix.M42);
        Vector4 depth = new(matrix.M13, matrix.M23, matrix.M33, matrix.M43);
        Vector4 w = new(matrix.M14, matrix.M24, matrix.M34, matrix.M44);
        ViewLimits limits = new() { sideCount = sideCount };
        limits.sides[0] = Normalize(w + x);
        limits.sides[1] = Normalize(w - x);
        limits.sides[2] = Normalize(w + y);
        limits.sides[3] = Normalize(w - y);
        limits.sides[4] = Normalize(depth);
        limits.sides[5] = Normalize(w - depth);
        return limits;
    }

    /// <summary>Makes a side count in units of the world. A perspective view has no far side, and nothing is beyond it.</summary>
    private static Vector4 Normalize(Vector4 side)
    {
        float length = new Vector3(side.X, side.Y, side.Z).Length();
        return length > 0.000001f ? side / length : Vector4.UnitW;
    }

    [InlineArray(SidesOfCamera)]
    private struct Sides
    {
        private Vector4 first;
    }
}
