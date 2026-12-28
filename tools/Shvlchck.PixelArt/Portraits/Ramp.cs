// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.PixelArt.Portraits;

/// <summary>The few colors of one material, from its line to where the light falls on it.</summary>
/// <param name="Line">The line around it.</param>
/// <param name="Dark">Its side away from the light.</param>
/// <param name="Middle">Its own color.</param>
/// <param name="Light">Its side toward the light.</param>
/// <param name="Shine">The few brightest pixels.</param>
internal readonly record struct Ramp(Color Line, Color Dark, Color Middle, Color Light, Color Shine)
{
    /// <summary>Makes a material from numbers such as 0x1f5fa8.</summary>
    public static Ramp FromHex(int line, int dark, int middle, int light, int shine)
    {
        return new Ramp(ReadHex(line), ReadHex(dark), ReadHex(middle), ReadHex(light), ReadHex(shine));
    }

    private static Color ReadHex(int color)
    {
        return new Color((color >> 16) / 255f, ((color >> 8) & 0xff) / 255f, (color & 0xff) / 255f);
    }
}
