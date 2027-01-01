// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>The light of a place, also on its way to another one.</summary>
/// <param name="Light">The light that is everywhere.</param>
/// <param name="Mood">The color over the finished picture.</param>
/// <param name="DarkCorners">How dark the corners are, from 0 to 1.</param>
internal readonly record struct ShownLight(Color Light, ColorMood Mood, float DarkCorners)
{
    public static ShownLight From(PlaceLight light)
    {
        ColorMood mood = new(light.Tint ?? Color.White, light.Colorfulness ?? 1f, light.Contrast ?? 1f);
        return new ShownLight(light.Light, mood, light.DarkCorners ?? 0f);
    }

    public static ShownLight Blend(in ShownLight from, in ShownLight to, float amount)
    {
        return new ShownLight(
            Color.Blend(from.Light, to.Light, amount),
            ColorMood.Blend(from.Mood, to.Mood, amount),
            float.Lerp(from.DarkCorners, to.DarkCorners, amount));
    }

    /// <summary>Gives the same place with less light. Lamps and what shines stay as bright as they are.</summary>
    /// <param name="lightLeft">The part of the light that is left.</param>
    /// <param name="darkerCorners">How much darker the corners are.</param>
    public ShownLight Dim(float lightLeft, float darkerCorners)
    {
        return this with { Light = Weaken(Light, lightLeft), DarkCorners = Math.Clamp(DarkCorners + darkerCorners, 0f, 1f) };
    }

    /// <summary>Gives the same place behind a dark veil, which covers lamps too.</summary>
    /// <param name="brightness">How much of the picture can be seen, from 0 to 1.</param>
    public ShownLight Veil(float brightness)
    {
        // The contrast counts after the tint. A weak one would make the black gray.
        float contrast = float.Lerp(1f, Mood.Contrast, brightness);
        return this with { Mood = Mood with { Tint = Weaken(Mood.Tint, brightness), Contrast = contrast } };
    }

    private static Color Weaken(Color color, float part)
    {
        return new Color(color.Red * part, color.Green * part, color.Blue * part, color.Alpha);
    }
}
