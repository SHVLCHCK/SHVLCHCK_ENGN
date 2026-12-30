// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Changes colors from sRGB, a scale made for the eye, to a linear scale, on which light can be added up.</summary>
/// <remarks>LitMesh.frag.hlsl does the same with the colors of a surface.</remarks>
internal static class ColorScale
{
    /// <summary>Gives the red, green and blue of a light. The alpha does not count.</summary>
    public static Vector3 ToLinear(Color color)
    {
        return new Vector3(ToLinear(color.Red), ToLinear(color.Green), ToLinear(color.Blue));
    }

    /// <summary>Gives a color on the linear scale, with the same alpha.</summary>
    public static Color ToLight(Color color)
    {
        return new Color(ToLinear(color.Red), ToLinear(color.Green), ToLinear(color.Blue), color.Alpha);
    }

    /// <summary>Gives a part of a color for the eye back.</summary>
    public static float FromLinear(float value)
    {
        return value <= 0.0031308f ? MathF.Max(value, 0f) * 12.92f : (1.055f * MathF.Pow(value, 1f / 2.4f)) - 0.055f;
    }

    private static float ToLinear(float value)
    {
        return value <= 0.04045f ? MathF.Max(value, 0f) / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    }
}
