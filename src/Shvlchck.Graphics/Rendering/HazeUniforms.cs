// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The haze of a picture for Haze.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct HazeUniforms
{
    /// <summary>Where the viewer is.</summary>
    public Vector3 Eye;
    public float StartDistance;
    public Vector3 Color;
    public float HalvingsPerUnit;
    public float MostHaze;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector3 Unused;

    /// <param name="haze">The haze.</param>
    /// <param name="eye">Where the viewer is.</param>
    /// <param name="horizon">The color of a haze that has none of its own.</param>
    public static HazeUniforms From(in HazePose haze, Vector3 eye, Color horizon)
    {
        Color color = haze.Color ?? horizon;

        return new HazeUniforms
        {
            Eye = eye,
            StartDistance = haze.StartDistance,
            Color = new Vector3(color.Red, color.Green, color.Blue),
            HalvingsPerUnit = 1f / haze.HalfDistance,
            MostHaze = haze.MostHaze,
        };
    }

    /// <summary>The same for bright light, whose shaders always have a haze and want its color on the linear scale.</summary>
    /// <param name="haze">The haze, or null when there is none.</param>
    /// <param name="eye">Where the viewer is, or null for a flat view.</param>
    /// <param name="horizon">The color of a haze that has none of its own.</param>
    public static HazeUniforms ForBrightLight(HazePose? haze, Vector3? eye, Color horizon)
    {
        return haze is HazePose usedHaze && eye is Vector3 usedEye
            ? From(usedHaze with { Color = ColorScale.ToLight(usedHaze.Color ?? horizon) }, usedEye, horizon)
            : default;
    }
}
