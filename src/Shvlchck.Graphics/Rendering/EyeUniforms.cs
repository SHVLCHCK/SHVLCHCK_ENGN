// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How the eyes adapt until this picture, for AdaptEyes.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct EyeUniforms
{
    /// <summary>After the time that a game sets, this part of the difference is left, which nobody sees anymore.</summary>
    private const float PartLeft = 0.05f;

    public float Strength;
    public float MostDarker;
    public float MostBrighter;
    public float ShareToDark;
    public float ShareToBright;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector3 Unused;

    /// <param name="eyes">The eyes.</param>
    /// <param name="seconds">How much time went by since the last picture. It can be infinite.</param>
    public static EyeUniforms From(EyeAdaptation eyes, float seconds)
    {
        return new EyeUniforms
        {
            Strength = eyes.Strength,
            MostDarker = MathF.Log2(eyes.MostDarker),
            MostBrighter = MathF.Log2(eyes.MostBrighter),
            ShareToDark = FindShare(seconds, eyes.SecondsToDark),
            ShareToBright = FindShare(seconds, eyes.SecondsToBright),
        };
    }

    private static float FindShare(float seconds, float secondsNeeded)
    {
        bool isAtOnce = secondsNeeded == 0f || float.IsInfinity(seconds);
        return isAtOnce ? 1f : 1f - MathF.Pow(PartLeft, seconds / secondsNeeded);
    }
}
