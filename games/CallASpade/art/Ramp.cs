// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>The few colors of one material, from its line to where the light falls on it.</summary>
/// <param name="Line">The line around it.</param>
/// <param name="Dark">Its side away from the light.</param>
/// <param name="Middle">Its own color.</param>
/// <param name="Light">Its side toward the light.</param>
/// <param name="Shine">The few brightest pixels.</param>
internal readonly record struct Ramp(Color Line, Color Dark, Color Middle, Color Light, Color Shine)
{
    /// <summary>Makes all colors of a material from one. Light is warm and shadows are cold, as in a room with a fire.</summary>
    public static Ramp From(Color color)
    {
        Color warm = Palette.FromBytes(0xff, 0xe6, 0xb0);
        return new Ramp(
            Color.Blend(color, Palette.Night, 0.72f),
            Color.Blend(color, Palette.Night, 0.36f),
            color,
            Color.Blend(color, warm, 0.28f),
            Color.Blend(color, warm, 0.6f));
    }
}
