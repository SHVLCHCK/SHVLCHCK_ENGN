// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The effects of a picture for Effects.frag.hlsl and WorldLight.hlsli. The fields are in the same order there. The first one
/// reads only the start.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct EffectsUniforms
{
    /// <summary>Red, green and blue, on the linear scale.</summary>
    public Vector3 LightEverywhere;
    public float HaloStrength;
    public Vector3 MoodTint;
    public float Colorfulness;
    public Vector4 Flash;
    public float Contrast;
    public float DarkCorners;

    /// <summary>1 when lamps in space shine, whose light is soft and would show rings on a screen without a pattern.</summary>
    public float HasSoftLight;

    /// <summary>How much of the picture is only black and white. Below 0, both are swapped.</summary>
    public float BlackAndWhite;
    public float Brightness;
    public float WhiteFrom;
    public float GlareFrom;
    public float GlareStrength;

    public static EffectsUniforms From(in EffectsPose effects)
    {
        ColorMood mood = effects.Mood;

        return new EffectsUniforms
        {
            LightEverywhere = ColorScale.ToLinear(effects.LightColor),
            HaloStrength = effects.HaloStrength,
            MoodTint = new Vector3(mood.Tint.Red, mood.Tint.Green, mood.Tint.Blue),
            Colorfulness = mood.Colorfulness,
            Flash = new Vector4(effects.Flash.Red, effects.Flash.Green, effects.Flash.Blue, effects.Flash.Alpha),
            Contrast = mood.Contrast,
            DarkCorners = effects.DarkCorners,
            BlackAndWhite = effects.BlackAndWhite,
        };
    }

    /// <param name="effects">What happens to the colors.</param>
    /// <param name="light">The bright light.</param>
    /// <param name="size">The size of the picture.</param>
    public static EffectsUniforms From(in EffectsPose effects, in BrightLightPose light, ScreenSize size)
    {
        return From(effects) with
        {
            Brightness = light.Brightness,
            WhiteFrom = light.WhiteFrom,
            GlareFrom = light.GlareFrom,
            GlareStrength = light.GlareStrength / GlareRenderer.CountPictures(size),
        };
    }
}
