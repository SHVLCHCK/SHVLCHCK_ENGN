// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One thing with a <see cref="MixedPattern"/>, in the form that PatternPainting.vert.hlsl reads. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PatternInstance
{
    /// <summary>The number of the mask for a band, after those of <see cref="PatternMask"/>.</summary>
    public const int BandMask = 7;

    /// <summary>Three small numbers share one place, each in steps of this.</summary>
    public const int NumbersPerPlace = 16;

    /// <summary>Says that there is no ground. The shader compares with half of it.</summary>
    private const float NoGround = -1e9f;

    /// <summary>How a wall leans on the picture of a flat camera, for each unit that it goes toward the viewer.</summary>
    internal static readonly Vector2 SlantOfWall = new(-0.32f, -0.13f);

    /// <summary>The place of the corner, and the number of the first <see cref="PatternForm"/>.</summary>
    public Vector4 BottomLeft;

    /// <summary>The place of the corner, and the number of the second one.</summary>
    public Vector4 BottomRight;

    /// <summary>The place of the corner, and the mix, the mask and the growth in one number.</summary>
    public Vector4 TopLeft;

    /// <summary>The place of the corner, and the seconds.</summary>
    public Vector4 TopRight;

    /// <summary>How far the corners are from the center: left, bottom, right and top. For a band, it is where they are in the pattern.</summary>
    public Vector4 Area;

    /// <summary>Two rows that turn the way from the center into a place of the pattern, which goes from -1 to 1.</summary>
    public Vector4 ToPattern;

    /// <summary>Where the pixels of the art begin, seen from the center, their size, and the number of color steps.</summary>
    public Vector4 Blocks;

    /// <summary>How often both patterns come again, the number for chance, and the width of the ring.</summary>
    public Vector4 Repeats;

    /// <summary>How fast it moves to the right and up, how fast it turns, and how much it stretches.</summary>
    public Vector4 Motion;

    /// <summary>How much it swings, how much has grown, how much color is between its lines, and 1 for hard edges.</summary>
    public Vector4 Shape;

    /// <summary>The brightness, the halo, the heat, and how much its light covers what is behind it.</summary>
    public Vector4 Shine;

    /// <summary>The radius of the ball or 0, how far the glow at the ground reaches, how high the ground is, and the softness.</summary>
    public Vector4 Surroundings;
    public PackedColor Color;
    public PackedColor HotColor;

    /// <summary>The color at the right side, which only a band has.</summary>
    public PackedColor EndColor;

    /// <summary>The graphics card wants the groups of four to be complete.</summary>
    public uint Unused;
    public PackedFour FirstHits;
    public PackedFour LastHits;

    /// <summary>The middle of its four corners.</summary>
    public readonly Vector3 Center => (ToPlace(BottomLeft) + ToPlace(BottomRight) + ToPlace(TopLeft) + ToPlace(TopRight)) / 4f;

    /// <summary>How much of it gives light by itself.</summary>
    public readonly float Heat => Shine.Z;

    /// <summary>How strong the soft light around it is.</summary>
    public readonly float Halo => Shine.Y;

    /// <summary>Whether it covers a ball.</summary>
    public readonly bool IsBall => Surroundings.X > 0f;

    /// <summary>Whether somebody has to find out how far away solid things are.</summary>
    public readonly bool NeedsDistances => IsBall || Surroundings.Y > 0f || Surroundings.W > 0f;

    /// <param name="painting">What to paint.</param>
    /// <param name="camera">The camera, which decides where the corners are.</param>
    public static PatternInstance From(in PatternPainting painting, in CameraPose camera)
    {
        PatternInstance instance = CreateLook(painting, hasGround: camera.Eye is null);

        if (painting.IsBall)
        {
            instance.PlaceBall(painting, camera);
        }
        else
        {
            instance.PlaceFlat(painting, camera);
        }

        return instance;
    }

    /// <summary>Gives everything except the corners and the place of the pattern on them.</summary>
    /// <param name="painting">What to paint.</param>
    /// <param name="hasGround">Whether the painting says where the ground is. Otherwise the picture knows it.</param>
    public static PatternInstance CreateLook(in PatternPainting painting, bool hasGround)
    {
        MixedPattern pattern = painting.Pattern;
        PaintingLook look = painting.Look;
        (PackedFour firstHits, PackedFour lastHits) = painting.Hits.GetPacked();
        PackedColor color = PackedColor.From(painting.Color);

        return new PatternInstance
        {
            BottomLeft = new Vector4(0f, 0f, 0f, (float)pattern.Form),
            BottomRight = new Vector4(0f, 0f, 0f, (float)pattern.Second),
            TopLeft = new Vector4(0f, 0f, 0f, PackChoices(pattern.Mix, (int)pattern.Mask, pattern.Growth)),
            TopRight = new Vector4(0f, 0f, 0f, painting.Seconds),
            ToPattern = new Vector4(1f, 0f, 0f, 1f),
            Blocks = new Vector4(0f, 0f, look.PixelSize, look.ColorSteps),
            Repeats = new Vector4(pattern.Repeat, pattern.SecondRepeat, painting.Chance, pattern.RingWidth),
            Motion = new Vector4(pattern.Flow, pattern.Spin, pattern.Stretch),
            Shape = new Vector4(pattern.Wobble, pattern.Grown, pattern.Fill, look.HasHardEdges ? 1f : 0f),
            Shine = new Vector4(painting.Brightness, painting.Halo, painting.Heat, painting.LightCover),
            Surroundings = new Vector4(
                0f, painting.GroundGlow, hasGround ? painting.GroundHeight ?? NoGround : NoGround, hasGround ? 0f : painting.Softness),
            Color = color,
            HotColor = PackedColor.From(painting.HotColor),
            EndColor = color,
            FirstHits = firstHits,
            LastHits = lastHits,
        };
    }

    public static float PackChoices(PatternMix mix, int mask, PatternGrowth growth)
    {
        return (float)mix + (mask * NumbersPerPlace) + ((float)growth * NumbersPerPlace * NumbersPerPlace);
    }

    /// <summary>Sets the corners, and keeps the numbers beside them.</summary>
    public void SetCorners(Vector3 bottomLeft, Vector3 bottomRight, Vector3 topLeft, Vector3 topRight)
    {
        BottomLeft = new Vector4(bottomLeft, BottomLeft.W);
        BottomRight = new Vector4(bottomRight, BottomRight.W);
        TopLeft = new Vector4(topLeft, TopLeft.W);
        TopRight = new Vector4(topRight, TopRight.W);
    }

    private static Vector3 ToPlace(Vector4 corner)
    {
        return new Vector3(corner.X, corner.Y, corner.Z);
    }

    /// <summary>Puts a square around the ball that faces the camera. The shader finds out where the ball is in it.</summary>
    private void PlaceBall(in PatternPainting painting, in CameraPose camera)
    {
        float radius = MathF.Max(painting.Size.X / 2f, 0.0001f);
        float pixel = painting.Look.PixelSize;
        Vector3 middle = painting.Position;
        float reach = radius + pixel;

        if (camera.Eye is not null)
        {
            (middle, reach) = PaintingInstance.FindSquareAround(painting.Position, radius + pixel, camera);
        }

        Vector3 toRight = camera.Right * reach;
        Vector3 toTop = camera.Up * reach;
        SetCorners(middle - toRight - toTop, middle + toRight - toTop, middle - toRight + toTop, middle + toRight + toTop);

        // The square is not always around the center, so the shader gets that one instead of the way from it.
        Area = new Vector4(painting.Position, 0f);
        ToPattern = new Vector4(painting.Rotation, 0f, 0f, 0f);
        Surroundings.X = radius;
        SetBlockStart(painting.Position, camera);
    }

    private void PlaceFlat(in PatternPainting painting, in CameraPose camera)
    {
        bool isSlanted = painting.WallDirection is not null && camera.Eye is null;
        (Vector3 right, Vector3 up) = isSlanted ? (Vector3.UnitX, Vector3.UnitY) : FindDirections(painting, camera);
        Vector2 halfSize = Vector2.Max(painting.Size / 2f, new Vector2(0.0001f));
        Matrix3x2 toWorld = Matrix3x2.CreateScale(halfSize) * Matrix3x2.CreateRotation(painting.Rotation);

        if (isSlanted)
        {
            // The width of the wall goes toward the viewer. A wall that looks to the left is seen from its other side.
            float side = painting.WallDirection!.Value.X < 0f ? -1f : 1f;
            toWorld *= new Matrix3x2(SlantOfWall.X * side, SlantOfWall.Y * side, 0f, 1f, 0f, 0f);
        }

        // The corners of the pattern decide how far the rectangle reaches. A pixel of the art that is only partly inside belongs to it as well.
        Vector2 reach = new Vector2(
            MathF.Abs(toWorld.M11) + MathF.Abs(toWorld.M21), MathF.Abs(toWorld.M12) + MathF.Abs(toWorld.M22)) + new Vector2(painting.Look.PixelSize);
        Vector3 toRight = right * reach.X;
        Vector3 toTop = up * reach.Y;
        SetCorners(
            painting.Position - toRight - toTop,
            painting.Position + toRight - toTop,
            painting.Position - toRight + toTop,
            painting.Position + toRight + toTop);
        Area = new Vector4(-reach, reach.X, reach.Y);
        Matrix3x2.Invert(toWorld, out Matrix3x2 toPattern);
        ToPattern = new Vector4(toPattern.M11, toPattern.M21, toPattern.M12, toPattern.M22);
        SetBlockStart(painting.Position, camera);
    }

    private void SetBlockStart(Vector3 center, in CameraPose camera)
    {
        Vector4 start = PaintingInstance.FindBlockStart(center, Blocks.Z, camera);
        Blocks.X = start.X;
        Blocks.Y = start.Y;
    }

    internal static (Vector3 Right, Vector3 Up) FindDirections(in PatternPainting painting, in CameraPose camera)
    {
        if (painting.WallDirection is Vector3 looks)
        {
            // A wall that looks straight up is a floor.
            Vector3 normal = Vector3.Normalize(looks);
            Vector3 upright = MathF.Abs(normal.Y) < 0.99f ? Vector3.UnitY : -Vector3.UnitZ;
            Vector3 aside = Vector3.Normalize(Vector3.Cross(upright, normal));
            return (aside, Vector3.Cross(normal, aside));
        }

        return PaintingInstance.FindDirections(painting.LiesOnGround, painting.Facing, camera);
    }
}
