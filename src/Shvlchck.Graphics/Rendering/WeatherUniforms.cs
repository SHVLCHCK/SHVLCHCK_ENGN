// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How wet and how white the world is and where its roofs are, for WeatherNumbers.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WeatherUniforms
{
    /// <summary>Lower than anything, for a world without a sea.</summary>
    private const float Nowhere = -1_000_000f;

    /// <summary>The X and Z in the middle of the picture of the roofs.</summary>
    public Vector2 RoofMiddle;

    /// <summary>How far that picture reaches to each side.</summary>
    public float RoofReach;

    /// <summary>The highest Y on it.</summary>
    public float RoofTop;

    /// <summary>How far down it reaches from there.</summary>
    public float RoofDepth;
    public float RoofPixel;
    public float SeaHeight;
    public float Cover;
    public Vector3 SnowColor;
    public float Wetness;
    public float Puddles;
    public float Rain;
    public float Seconds;

    /// <summary>1 when the picture of the mirrored world is there.</summary>
    public float HasMirror;
    public Vector4 MirrorArea;
    public float MirrorHeight;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;
    public Vector2 PictureSize;

    /// <param name="weather">The weather.</param>
    /// <param name="roofs">Where the picture of the roofs is.</param>
    /// <param name="waters">The waters of the frame. What falls lands on a sea too, which is on no picture.</param>
    /// <param name="hasMirror">Whether the picture of the mirrored world is there and belongs to this view.</param>
    /// <param name="size">The size of the picture.</param>
    public static WeatherUniforms From(
        in WeatherPose weather, in RoofPose roofs, ReadOnlySpan<WaterInstance> waters, bool hasMirror, ScreenSize size)
    {
        WeatherUniforms uniforms = new()
        {
            RoofMiddle = roofs.Middle,
            RoofReach = roofs.Reach,
            RoofTop = roofs.Top,
            RoofDepth = RoofPose.Depth,
            RoofPixel = roofs.PixelSize,
            SeaHeight = FindSeaHeight(waters),
            Cover = weather.Cover,
            SnowColor = weather.SnowLight,
            Wetness = weather.Wetness,
            Puddles = weather.Puddles,
            Rain = weather.Rain,
            Seconds = weather.Seconds,
            PictureSize = new Vector2(size.Width, size.Height),
        };

        if (hasMirror && weather.MirrorArea is PuddleArea area)
        {
            uniforms.HasMirror = 1f;
            uniforms.MirrorArea = new Vector4(area.From, area.To.X, area.To.Y);
            uniforms.MirrorHeight = area.Height;
        }

        return uniforms;
    }

    private static float FindSeaHeight(ReadOnlySpan<WaterInstance> waters)
    {
        foreach (ref readonly WaterInstance water in waters)
        {
            if (water.Waves is not null)
            {
                return water.Position.Y;
            }
        }

        return Nowhere;
    }
}

/// <summary>What materials need to know in a wet or white world: how it is seen, and the weather.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WeatheredViewUniforms
{
    public MaterialViewUniforms View;
    public WeatherUniforms Weather;
}

/// <summary>What copies, grass and flags need to know in a wet or white world.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WeatheredFoliageUniforms
{
    public FoliageLightUniforms Light;
    public WeatherUniforms Weather;
}
