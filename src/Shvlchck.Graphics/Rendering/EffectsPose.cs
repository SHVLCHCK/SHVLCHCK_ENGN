// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the effects were like when the game gave them to the frame.</summary>
internal readonly record struct EffectsPose(
    Color LightColor, ColorMood Mood, float DarkCorners, Color Flash, float HaloStrength, float HaloReach, int LastLayer, float BlackAndWhite)
{
    /// <summary>For a frame without effects of its own that needs the last pass for something else. It changes nothing.</summary>
    public static EffectsPose Neutral { get; } = new(new WorldEffects());

    public EffectsPose(WorldEffects effects)
        : this(
            effects.LightColor,
            effects.Mood,
            effects.DarkCorners,
            effects.Flash,
            effects.HaloStrength,
            effects.HaloReach,
            effects.LastLayer ?? int.MaxValue,
            effects.IsBlackAndWhiteSwapped ? -effects.BlackAndWhite : effects.BlackAndWhite)
    {
    }
}
