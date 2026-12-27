// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The effects of a picture for Effects.frag.hlsl. The fields are in the same order there.</summary>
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

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 Unused;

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
        };
    }
}
