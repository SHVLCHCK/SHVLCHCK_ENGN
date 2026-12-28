// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What the bright light was like when the game gave it to the frame.</summary>
internal readonly record struct BrightLightPose(
    float Brightness,
    EyeAdaptation? Eyes,
    float WhiteFrom,
    float GlareStrength,
    float GlareFrom,
    float SunBrightness,
    float SunDegrees)
{
    public BrightLightPose(BrightLight light)
        : this(
            light.Brightness,
            light.Eyes,
            light.WhiteFrom,
            light.GlareStrength,
            light.GlareFrom,
            light.SunBrightness,
            light.SunDegrees)
    {
    }
}
