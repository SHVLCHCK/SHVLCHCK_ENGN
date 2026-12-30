// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One thing that is painted by a formula, in the form that Painting.vert.hlsl reads. The fields are in the same order there.</summary>
/// <remarks>It has four corners, so that a cloud that faces the camera and a piece of a band can be drawn together.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct PaintingInstance
{
    /// <summary>The number of the pattern that only <see cref="Ribbon"/> uses.</summary>
    public const float BandPattern = 4f;

    /// <summary>The number of the pattern for a band between the handle and the tip of something that swings.</summary>
    public const float BladePattern = 5f;

    /// <summary>The pattern for the mixing of two colors in pixel art comes back after so many pixels.</summary>
    private const double MixingBlocks = 4.0;

    /// <summary>The place of the corner, and the number of the <see cref="PaintingPattern"/>.</summary>
    public Vector4 BottomLeft;

    /// <summary>The place of the corner, and the seconds.</summary>
    public Vector4 BottomRight;

    /// <summary>The place of the corner, and the number for chance.</summary>
    public Vector4 TopLeft;

    /// <summary>The place of the corner, and how far something solid must be behind it.</summary>
    public Vector4 TopRight;

    /// <summary>
    /// What of the pattern the corners show: left, bottom, right and top. The whole pattern goes from -1 to 1. For a mark on a surface, it is
    /// which way the surface looks, and how far the mark is turned on it.
    /// </summary>
    public Vector4 Area;

    /// <summary>Half the width and height, the size of a pixel of the art, and the number of color steps.</summary>
    public Vector4 Blocks;

    /// <summary>
    /// Where the pixels of the art begin, seen from the center, and the number of the first one to the right and up. For a mark on a surface, it
    /// is the center.
    /// </summary>
    public Vector4 BlockStart;

    /// <summary>The heat, how worn it is, the detail, and the width of the outline.</summary>
    public Vector4 Look;

    /// <summary>The brightness, the halo, 1 for hard edges, and how much its light covers what is behind it.</summary>
    public Vector4 Shine;
    public PackedColor Color;
    public PackedColor GlowColor;
    public PackedColor HotColor;

    /// <summary>How far the pattern is turned between its corners, in radians and counterclockwise.</summary>
    public float Turned;

    /// <summary>The middle of its four corners.</summary>
    public readonly Vector3 Center => (ToPlace(BottomLeft) + ToPlace(BottomRight) + ToPlace(TopLeft) + ToPlace(TopRight)) / 4f;

    /// <summary>How much of it gives light by itself.</summary>
    public readonly float Heat => Look.X;

    /// <summary>How strong the soft light around it is.</summary>
    public readonly float Halo => Shine.Y;

    /// <summary>Whether it fades where it meets something solid.</summary>
    public readonly bool IsSoft => TopRight.W > 0f;

    /// <param name="painting">What to paint.</param>
    /// <param name="camera">The camera, which decides where the corners are.</param>
    public static PaintingInstance From(in Painting painting, in CameraPose camera)
    {
        PaintingLook look = painting.Look;

        // The pixels of the art stay straight, and so does the light on a cloud. Only their pattern turns.
        float turned = look.PixelSize > 0f || painting.Pattern == PaintingPattern.Cloud ? painting.Rotation : 0f;
        (Vector3 right, Vector3 up) = FindDirections(painting, camera, painting.Rotation - turned);
        Vector2 halfSize = Vector2.Max(painting.Size / 2f, new Vector2(0.0001f));

        // A pixel of the art that is only partly inside belongs to it as well, so there is room for one more on each side.
        Vector2 reach = (FindReach(halfSize, turned, painting.Pattern == PaintingPattern.Strip) + new Vector2(look.PixelSize)) / halfSize;
        Vector3 toRight = right * (halfSize.X * reach.X);
        Vector3 toTop = up * (halfSize.Y * reach.Y);

        return new PaintingInstance
        {
            BottomLeft = new Vector4(painting.Position - toRight - toTop, (float)painting.Pattern),
            BottomRight = new Vector4(painting.Position + toRight - toTop, painting.Pattern == PaintingPattern.Slice ? painting.Opening : painting.Seconds),
            TopLeft = new Vector4(painting.Position - toRight + toTop, painting.Chance),
            TopRight = new Vector4(painting.Position + toRight + toTop, camera.Eye is null ? 0f : painting.Softness),
            Area = new Vector4(-reach, reach.X, reach.Y),
            Blocks = new Vector4(halfSize, look.PixelSize, look.ColorSteps),
            BlockStart = FindBlockStart(painting.Position, look.PixelSize, camera),
            Look = new Vector4(painting.Heat, painting.Wear, painting.Detail, look.Outline),
            Shine = new Vector4(painting.Brightness, painting.Halo, look.HasHardEdges ? 1f : 0f, painting.LightCover),
            Color = PackedColor.From(painting.Color),
            GlowColor = PackedColor.From(painting.GlowColor),
            HotColor = PackedColor.From(painting.HotColor),
            Turned = turned,
        };
    }

    /// <summary>Whether a painting is a mark that lies on what is solid there. Only a perspective camera shows how far away that is.</summary>
    public static bool IsOnSurface(in Painting painting, in CameraPose camera)
    {
        return painting.SurfaceReach > 0f && camera.Eye is not null;
    }

    /// <summary>
    /// Makes a mark on a surface. Its corners only have to cover every place on the picture where it can be, and the shader finds out where the
    /// surface is.
    /// </summary>
    public static PaintingInstance OnSurface(in Painting painting, in CameraPose camera)
    {
        Vector2 halfSize = Vector2.Max(painting.Size / 2f, new Vector2(0.0001f));
        float radius = new Vector3(halfSize, painting.SurfaceReach).Length();
        (Vector3 middle, float reach) = FindSquareAround(painting.Position, radius, camera);
        Vector3 toRight = camera.Right * reach;
        Vector3 toTop = camera.Up * reach;
        PaintingLook look = painting.Look;

        return new PaintingInstance
        {
            BottomLeft = new Vector4(middle - toRight - toTop, (float)painting.Pattern),
            BottomRight = new Vector4(middle + toRight - toTop, painting.Pattern == PaintingPattern.Slice ? painting.Opening : painting.Seconds),
            TopLeft = new Vector4(middle - toRight + toTop, painting.Chance),
            TopRight = new Vector4(middle + toRight + toTop, painting.SurfaceReach),
            Area = new Vector4(Vector3.Normalize(painting.SurfaceDirection), painting.Rotation),
            Blocks = new Vector4(halfSize, look.PixelSize, look.ColorSteps),
            BlockStart = new Vector4(painting.Position, 0f),
            Look = new Vector4(painting.Heat, painting.Wear, painting.Detail, look.Outline),
            Shine = new Vector4(painting.Brightness, painting.Halo, look.HasHardEdges ? 1f : 0f, painting.LightCover),
            Color = PackedColor.From(painting.Color),
            GlowColor = PackedColor.From(painting.GlowColor),
            HotColor = PackedColor.From(painting.HotColor),
        };
    }

    /// <summary>Gives a square that faces a perspective camera and covers every place on the picture where a ball is.</summary>
    /// <param name="center">The middle of the ball.</param>
    /// <param name="radius">The radius of the ball.</param>
    /// <param name="camera">The camera.</param>
    /// <returns>The middle of the square, and how far it reaches to each side.</returns>
    public static (Vector3 Middle, float Reach) FindSquareAround(Vector3 center, float radius, in CameraPose camera)
    {
        // From so near, a square around the ball would have to be very large, so it covers all of the picture instead.
        const float NearestInRadii = 1.5f;
        const float WidestPicture = 5f;

        Vector3 fromEye = center - camera.Eye!.Value;
        float away = Vector3.Dot(fromEye, camera.Forward);

        if (fromEye.Length() < radius * NearestInRadii || away < radius)
        {
            bool isBehind = away < -radius;
            return isBehind ? (center, radius) : (camera.Target, camera.ViewHeight * WidestPicture);
        }

        // The edge of a ball is seen a little farther outside than its middle is wide.
        return (center, radius * fromEye.Length() / MathF.Max(away, 0.0001f) * 1.35f);
    }

    /// <summary>Gives how far an oval, or a strip with its corners, reaches to the right and up after it is turned.</summary>
    private static Vector2 FindReach(Vector2 halfSize, float turned, bool hasCorners)
    {
        if (turned == 0f || (halfSize.X == halfSize.Y && !hasCorners))
        {
            return halfSize;
        }

        (float sine, float cosine) = MathF.SinCos(turned);

        if (hasCorners)
        {
            (sine, cosine) = (MathF.Abs(sine), MathF.Abs(cosine));
            return new Vector2((halfSize.X * cosine) + (halfSize.Y * sine), (halfSize.X * sine) + (halfSize.Y * cosine));
        }

        return new Vector2(
            new Vector2(halfSize.X * cosine, halfSize.Y * sine).Length(),
            new Vector2(halfSize.X * sine, halfSize.Y * cosine).Length());
    }

    private static Vector3 ToPlace(Vector4 corner)
    {
        return new Vector3(corner.X, corner.Y, corner.Z);
    }

    private static (Vector3 Right, Vector3 Up) FindDirections(in Painting painting, in CameraPose camera, float rotation)
    {
        (Vector3 right, Vector3 up) = FindDirections(painting.LiesOnGround, painting.Facing, camera);

        if (rotation == 0f)
        {
            return (right, up);
        }

        (float sine, float cosine) = MathF.SinCos(rotation);
        return ((right * cosine) + (up * sine), (up * cosine) - (right * sine));
    }

    /// <summary>Gives the directions to the right and up of something that is not turned.</summary>
    public static (Vector3 Right, Vector3 Up) FindDirections(bool liesOnGround, SpriteFacing facing, in CameraPose camera)
    {
        return (liesOnGround, facing) switch
        {
            (true, _) => (Vector3.UnitX, -Vector3.UnitZ),
            (_, SpriteFacing.Camera) => (camera.Right, camera.Up),
            (_, SpriteFacing.Upright) => (UprightAxis.FindRight(camera.Forward), Vector3.UnitY),
            _ => (Vector3.UnitX, Vector3.UnitY),
        };
    }

    /// <summary>The pixels of all art in a flat world are in the same rows. In a world with depth, each painting has its own.</summary>
    public static Vector4 FindBlockStart(Vector3 center, float blockSize, in CameraPose camera)
    {
        if (blockSize == 0f || camera.Eye is not null)
        {
            return Vector4.Zero;
        }

        (float startX, float numberX) = FindBlockStart(center.X, blockSize);
        (float startY, float numberY) = FindBlockStart(center.Y, blockSize);
        return new Vector4(startX, startY, numberX, numberY);
    }

    private static (float Start, float Number) FindBlockStart(double place, double blockSize)
    {
        double number = Math.Floor(place / blockSize);
        return ((float)((number * blockSize) - place), (float)(number - (Math.Floor(number / MixingBlocks) * MixingBlocks)));
    }
}
