// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Which part of the world the picture of the roofs shows. It looks straight down.</summary>
/// <param name="Middle">The X and Z in its middle.</param>
/// <param name="Top">The highest Y on it. What is higher counts as if it were there.</param>
/// <param name="Reach">How far it reaches to each side.</param>
internal readonly record struct RoofPose(Vector2 Middle, float Top, float Reach)
{
    /// <summary>The width and height of the picture in pixels.</summary>
    public const int Size = 1024;

    /// <summary>How far down it reaches from <see cref="Top"/>, half of it below the camera's target. With 16 bits, a step is 3 thousandths.</summary>
    public const float Depth = 200f;

    /// <summary>The camera can go this part of the reach before the picture is taken again.</summary>
    private const float FarFromMiddle = 0.25f;

    public float PixelSize => 2f * Reach / Size;

    /// <summary>
    /// Places the world on the picture, for multiplying with a row vector on the left. X goes to the right, and -Z up. The depth runs from 1 at
    /// the top to 0 far below.
    /// </summary>
    public Matrix4x4 WorldToRoofs => new(
        1f / Reach, 0f, 0f, 0f,
        0f, 0f, 1f / Depth, 0f,
        0f, -1f / Reach, 0f, 0f,
        -Middle.X / Reach, Middle.Y / Reach, 1f - (Top / Depth), 1f);

    /// <summary>Gives the picture around a place. It moves by whole pixels, so that the edges of roofs stay where they are.</summary>
    public static RoofPose Around(Vector3 target, float reach)
    {
        float pixel = 2f * reach / Size;
        return new RoofPose(new Vector2(Snap(target.X, pixel), Snap(target.Z, pixel)), Snap(target.Y + (Depth / 2f), 1f), reach);
    }

    /// <summary>Whether a place is still near enough to the middle.</summary>
    public bool IsGoodFor(Vector3 target, float reach)
    {
        Vector2 way = new Vector2(target.X, target.Z) - Middle;
        float up = target.Y - (Top - (Depth / 2f));
        return reach == Reach && MathF.Max(MathF.Abs(way.X), MathF.Abs(way.Y)) <= reach * FarFromMiddle && MathF.Abs(up) <= Depth / 8f;
    }

    private static float Snap(float value, float step)
    {
        return MathF.Round(value / step) * step;
    }
}
