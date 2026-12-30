// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The colors of a sky and its sun for BrightSky.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BrightSkyUniforms
{
    public SkyUniforms Sky;
    public Vector3 TowardSun;

    /// <summary>How far its edge is from its middle, in radians.</summary>
    public float SunRadius;

    /// <summary>Red, green and blue on the linear scale, or 0 without a sun.</summary>
    public Vector3 SunLight;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;

    /// <param name="sky">The sky.</param>
    /// <param name="bright">What says how large and bright the sun is.</param>
    /// <param name="light">What says where the sun is and which color it has, or null for no sun.</param>
    public static BrightSkyUniforms From(in SkyPose sky, in BrightLightPose bright, LightPose? light)
    {
        BrightSkyUniforms uniforms = new() { Sky = SkyUniforms.From(sky) };

        if (light is LightPose sunlight)
        {
            uniforms.TowardSun = -sunlight.Direction;
            uniforms.SunRadius = bright.SunDegrees / 2f * (MathF.PI / 180f);
            uniforms.SunLight = sunlight.DirectColor * bright.SunBrightness;
        }

        return uniforms;
    }
}
