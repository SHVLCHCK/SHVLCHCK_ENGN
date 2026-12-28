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

    /// <summary>What of the pattern the corners show: left, bottom, right and top. The whole pattern goes from -1 to 1.</summary>
    public Vector4 Area;

    /// <summary>Half the width and height, the size of a pixel of the art, and the number of color steps.</summary>
    public Vector4 Blocks;

    /// <summary>Where the pixels of the art begin, seen from the center, and the number of the first one to the right and up.</summary>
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
        Vector2 reach = (FindReach(halfSize, turned) + new Vector2(look.PixelSize)) / halfSize;
        Vector3 toRight = right * (halfSize.X * reach.X);
        Vector3 toTop = up * (halfSize.Y * reach.Y);

        return new PaintingInstance
        {
            BottomLeft = new Vector4(painting.Position - toRight - toTop, (float)painting.Pattern),
            BottomRight = new Vector4(painting.Position + toRight - toTop, painting.Seconds),
            TopLeft = new Vector4(painting.Position - toRight + toTop, painting.Chance),
            TopRight = new Vector4(painting.Position + toRight + toTop, camera.Eye is null ? 0f : painting.Softness),
            Area = new Vector4(-reach, reach.X, reach.Y),
            Blocks = new Vector4(halfSize, look.PixelSize, look.ColorSteps),
            BlockStart = FindBlockStart(painting, camera),
            Look = new Vector4(painting.Heat, painting.Wear, painting.Detail, look.Outline),
            Shine = new Vector4(painting.Brightness, painting.Halo, look.HasHardEdges ? 1f : 0f, painting.LightCover),
            Color = PackedColor.From(painting.Color),
            GlowColor = PackedColor.From(painting.GlowColor),
            HotColor = PackedColor.From(painting.HotColor),
            Turned = turned,
        };
    }

    /// <summary>Gives how far an oval reaches to the right and up after it is turned.</summary>
    private static Vector2 FindReach(Vector2 halfSize, float turned)
    {
        if (turned == 0f || halfSize.X == halfSize.Y)
        {
            return halfSize;
        }

        (float sine, float cosine) = MathF.SinCos(turned);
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
        (Vector3 right, Vector3 up) = painting switch
        {
            { LiesOnGround: true } => (Vector3.UnitX, -Vector3.UnitZ),
            { Facing: SpriteFacing.Camera } => (camera.Right, camera.Up),
            { Facing: SpriteFacing.Upright } => (UprightAxis.FindRight(camera.Forward), Vector3.UnitY),
            _ => (Vector3.UnitX, Vector3.UnitY),
        };

        if (rotation == 0f)
        {
            return (right, up);
        }

        (float sine, float cosine) = MathF.SinCos(rotation);
        return ((right * cosine) + (up * sine), (up * cosine) - (right * sine));
    }

    /// <summary>The pixels of all art in a flat world are in the same rows. In a world with depth, each painting has its own.</summary>
    private static Vector4 FindBlockStart(in Painting painting, in CameraPose camera)
    {
        float blockSize = painting.Look.PixelSize;

        if (blockSize == 0f || camera.Eye is not null)
        {
            return Vector4.Zero;
        }

        (float startX, float numberX) = FindBlockStart(painting.Position.X, blockSize);
        (float startY, float numberY) = FindBlockStart(painting.Position.Y, blockSize);
        return new Vector4(startX, startY, numberX, numberY);
    }

    private static (float Start, float Number) FindBlockStart(double place, double blockSize)
    {
        double number = Math.Floor(place / blockSize);
        return ((float)((number * blockSize) - place), (float)(number - (Math.Floor(number / MixingBlocks) * MixingBlocks)));
    }
}
