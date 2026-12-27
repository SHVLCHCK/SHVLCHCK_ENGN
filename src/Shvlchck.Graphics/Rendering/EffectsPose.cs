// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the effects were like when the game gave them to the frame.</summary>
internal readonly record struct EffectsPose(
    Color LightColor, ColorMood Mood, float DarkCorners, Color Flash, float HaloStrength, float HaloReach, int LastLayer)
{
    public EffectsPose(WorldEffects effects)
        : this(
            effects.LightColor,
            effects.Mood,
            effects.DarkCorners,
            effects.Flash,
            effects.HaloStrength,
            effects.HaloReach,
            effects.LastLayer ?? int.MaxValue)
    {
    }
}
