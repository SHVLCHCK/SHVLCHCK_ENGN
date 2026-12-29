// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The corners of something in a flat view, for FlatArea.vert.hlsl. The fields are in the same order there.</summary>
/// <param name="Area">Left, bottom, right and top, in units of the world.</param>
/// <param name="Depth">How near it is, and three numbers that complete a group of four.</param>
[StructLayout(LayoutKind.Sequential)]
internal record struct FlatPlacement(Vector4 Area, Vector4 Depth);

/// <summary>How drops are drawn, for FlatFalling.vert.hlsl and FlatFalling.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FlatDropUniforms
{
    /// <summary>The size of a pixel of the art, the steps of color, 1 for hard edges, and how much time went by.</summary>
    public Vector4 Style;

    /// <summary>How near they are, how large a pixel of the picture is, and two numbers that nobody uses.</summary>
    public Vector4 Depth;

    public static FlatDropUniforms From(in FlatThing thing, float pixelOfPicture)
    {
        return new FlatDropUniforms
        {
            Style = FlatStyle.Of(thing.Look, thing.Seconds),
            Depth = new Vector4(thing.Depth, pixelOfPicture, 0f, 0f),
        };
    }
}

/// <summary>Fog or the snow on a ledge, for FogBank.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BankUniforms
{
    public Vector4 Area;

    /// <summary>Red, green and blue, and how much it hides.</summary>
    public Vector4 Color;

    /// <summary>The size of the lumps, how many holes there are, how soft the top is, and what makes it different from others.</summary>
    public Vector4 Lumps;

    /// <summary>How far it was carried, 1 for snow, and how deep the snow is.</summary>
    public Vector4 Movement;
    public Vector4 Style;

    public static BankUniforms From(in FogBank fog)
    {
        return new BankUniforms
        {
            Area = fog.Area,
            Color = new Vector4(fog.Color.Red, fog.Color.Green, fog.Color.Blue, fog.Color.Alpha * fog.Amount),
            Lumps = new Vector4(fog.LumpSize, fog.Lumps, fog.SoftTop, fog.Chance),
            Movement = new Vector4(fog.Carried, 0f, 0f),
            Style = FlatStyle.Of(fog.Look, fog.Seconds),
        };
    }

    /// <param name="ledge">What it lies on.</param>
    /// <param name="depth">How deep it is.</param>
    /// <param name="color">Its color.</param>
    /// <param name="look">How it is drawn.</param>
    public static BankUniforms OfSnow(in Ledge ledge, float depth, Color color, in PaintingLook look)
    {
        // It hangs over the edge of the ledge a little, and its lumps are higher than the rest.
        float below = MathF.Max(depth * 0.5f, look.PixelSize);
        return new BankUniforms
        {
            Area = new Vector4(ledge.Left, ledge.Height - below, ledge.Right, ledge.Height + (depth * 1.6f) + look.PixelSize),
            Color = new Vector4(color.Red, color.Green, color.Blue, 1f),
            Lumps = new Vector4(1f, 0f, 0f, 0f),
            Movement = new Vector4(ledge.Height, 0f, 1f, depth),
            Style = FlatStyle.Of(look, seconds: 0f),
        };
    }
}

/// <summary>Slime, for Slime.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SlimeUniforms
{
    public Vector4 Color;

    /// <summary>Red, green and blue, and how wide the edge is.</summary>
    public Vector4 EdgeColor;

    /// <summary>Red, green and blue, and how strong the light on it is.</summary>
    public Vector4 ShineColor;

    /// <summary>How hot it is, how bright, how strong its halo is, and how many drops there are.</summary>
    public Vector4 Heat;

    /// <summary>The heights of the ground and the ceiling, and two numbers that nobody uses.</summary>
    public Vector4 Limits;
    public Vector4 Style;
    public DropList Drops;

    public static SlimeUniforms From(in Slime slime, ReadOnlySpan<SlimeDrop> drops)
    {
        const float NoLimit = 1e9f;
        SlimeUniforms uniforms = new()
        {
            Color = new Vector4(slime.Color.Red, slime.Color.Green, slime.Color.Blue, slime.Color.Alpha),
            EdgeColor = new Vector4(slime.EdgeColor.Red, slime.EdgeColor.Green, slime.EdgeColor.Blue, slime.EdgeWidth),
            ShineColor = new Vector4(slime.ShineColor.Red, slime.ShineColor.Green, slime.ShineColor.Blue, slime.Shine),
            Heat = new Vector4(slime.Heat, slime.Brightness, slime.Halo, drops.Length),
            Limits = new Vector4(slime.GroundHeight ?? -NoLimit, slime.CeilingHeight ?? NoLimit, 0f, 0f),
            Style = FlatStyle.Of(slime.Look, slime.Seconds),
        };

        Span<Vector4> places = MemoryMarshal.CreateSpan(ref Unsafe.As<DropList, Vector4>(ref uniforms.Drops), Slime.MostDrops);

        for (int index = 0; index < drops.Length; index++)
        {
            places[index] = new Vector4(drops[index].Place, drops[index].Radius, 0f);
        }

        return uniforms;
    }

    /// <summary>Gives the area that the drops can cover together.</summary>
    public static Vector4 FindArea(ReadOnlySpan<SlimeDrop> drops, float edge)
    {
        // The field of a drop reaches this far. Many of them together never make a shape beyond it.
        const float ReachForRadius = 2.2f;
        Vector2 lowest = new(float.PositiveInfinity);
        Vector2 highest = new(float.NegativeInfinity);

        foreach (ref readonly SlimeDrop drop in drops)
        {
            Vector2 reach = new((drop.Radius * ReachForRadius) + edge);
            lowest = Vector2.Min(lowest, drop.Place - reach);
            highest = Vector2.Max(highest, drop.Place + reach);
        }

        return new Vector4(lowest, highest.X, highest.Y);
    }

    [InlineArray(Slime.MostDrops)]
    internal struct DropList
    {
        private Vector4 first;
    }
}

/// <summary>A sprite that wobbles, for Jelly.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct JellyUniforms
{
    public Vector4 TextureArea;

    /// <summary>Scaled by its alpha.</summary>
    public Vector4 Tint;

    /// <summary>The middle of its foot, its width, which is below 0 for a mirrored sprite, and its height.</summary>
    public Vector4 Foot;

    /// <summary>Its stretch, its lean and its bend, and 1 for whole pixels.</summary>
    public Vector4 Wobble;

    /// <summary>How large a pixel of the art is, how bright the sprite is by itself, and how strong its halo is.</summary>
    public Vector4 PixelsAndGlow;

    public static JellyUniforms From(in JellyInstance jelly, in SpriteInstance placed)
    {
        Vector4 tint = new(placed.Tint.Red, placed.Tint.Green, placed.Tint.Blue, placed.Tint.Alpha);
        tint /= byte.MaxValue;
        return new JellyUniforms
        {
            TextureArea = placed.TextureArea,
            Tint = new Vector4(tint.X, tint.Y, tint.Z, 1f) * tint.W,
            Foot = new Vector4(placed.Center.X, placed.Center.Y - (MathF.Abs(placed.Size.Y) / 2f), placed.Size.X, placed.Size.Y),
            Wobble = new Vector4(jelly.Wobble, jelly.PixelSize == Vector2.Zero ? 0f : 1f),
            PixelsAndGlow = new Vector4(jelly.PixelSize, jelly.Glow.Brightness, jelly.Glow.Halo),
        };
    }

    /// <summary>Gives the area that a wobbling sprite can cover.</summary>
    public static Vector4 FindArea(in SpriteInstance placed)
    {
        float width = MathF.Abs(placed.Size.X);
        float height = MathF.Abs(placed.Size.Y);
        float foot = placed.Center.Y - (height / 2f);
        float side = (width * 0.95f) + (height * 0.75f);
        return new Vector4(placed.Center.X - side, foot, placed.Center.X + side, foot + (height * 1.5f));
    }
}

/// <summary>Water seen from the side, for SideWater.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SideWaterUniforms
{
    /// <summary>So many places of the surface fit in. Each group of four numbers has two of them.</summary>
    public const int MostColumns = 512;

    /// <summary>Red, green and blue, and how deep one sees.</summary>
    public Vector4 DeepColor;

    /// <summary>Red, green and blue, and how wide the line is.</summary>
    public Vector4 LineColor;

    /// <summary>Red, green and blue, and how much foam there is.</summary>
    public Vector4 FoamColor;

    /// <summary>Where the first column is, how far it is to the next, how many there are, and how high the water is at rest.</summary>
    public Vector4 Columns;

    /// <summary>How much mirrors, how far down, how much of the surface is seen from above, and how deep the color begins.</summary>
    public Vector4 Mirror;

    /// <summary>How strong ripples are, how large, how far they have changed, and how far the water has flowed.</summary>
    public Vector4 Ripples;

    /// <summary>The beams, the net of light, the bending, and how much time went by.</summary>
    public Vector4 Light;
    public Vector4 Style;

    /// <summary>What to multiply X, Y and 1 with to get the pixel of the picture from the left, and how fast the water flows.</summary>
    public Vector4 ToPictureX;

    /// <summary>The same from the top, and a number that nobody uses.</summary>
    public Vector4 ToPictureY;

    /// <summary>Where the water begins and ends, and two numbers that nobody uses.</summary>
    public Vector4 Ends;
    public ColumnList Heights;

    /// <summary>Says where each place of the world is on the picture.</summary>
    public void UsePicture(in CameraPose camera, ScreenSize size)
    {
        float pixelsPerUnit = size.Height / camera.ViewHeight;
        Vector3 right = camera.Right * pixelsPerUnit;
        Vector3 down = camera.Up * -pixelsPerUnit;
        ToPictureX = new Vector4(right.X, right.Y, (size.Width / 2f) - Vector3.Dot(camera.Target, right), ToPictureX.W);
        ToPictureY = new Vector4(down.X, down.Y, (size.Height / 2f) - Vector3.Dot(camera.Target, down), 0f);
    }

    [InlineArray(MostColumns / 2)]
    internal struct ColumnList
    {
        private Vector4 first;
    }
}

/// <summary>What the shaders of a flat view need to know about a <see cref="PaintingLook"/>.</summary>
internal static class FlatStyle
{
    /// <summary>Gives the size of a pixel of the art, the steps of color, 1 for hard edges, and how much time went by.</summary>
    public static Vector4 Of(in PaintingLook look, float seconds)
    {
        return new Vector4(look.PixelSize, look.ColorSteps, look.HasHardEdges || look.PixelSize > 0f ? 1f : 0f, seconds);
    }
}
