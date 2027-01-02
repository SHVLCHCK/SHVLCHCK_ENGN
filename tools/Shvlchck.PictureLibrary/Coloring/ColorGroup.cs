// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>One of the colors that a picture is made of, with its tones.</summary>
/// <param name="Path">Where the tones are in the file, such as <c>materials/redRoof</c>.</param>
/// <param name="Name">What people call it, such as 'Roof'.</param>
/// <param name="Tones">Its tones, from dark to light where they have an order. There is at least one.</param>
/// <param name="Main">Which of the tones stands for all of them.</param>
internal sealed record ColorGroup(string Path, string Name, IReadOnlyList<ColorTone> Tones, int Main)
{
    /// <summary>
    /// The tones that a new color starts from: the first ones, or those that somebody set by hand. So nothing of the shading gets lost when a
    /// color goes to black and back.
    /// </summary>
    private IReadOnlyList<Color> Pattern { get; init; } = [.. Tones.Select(tone => tone.Color)];

    /// <summary>Gets the color that stands for all tones.</summary>
    public Color Color => Tones[Main].Color;

    /// <summary>Gives the same with another color, to which all tones go along.</summary>
    /// <param name="color">The new color. How see-through a tone is does not change.</param>
    public ColorGroup WithColor(Color color)
    {
        return this with
        {
            Tones = [.. Tones.Select((tone, index) => tone with { Color = FindTone(index, color) })],
        };
    }

    /// <summary>Gives the same with only one other tone.</summary>
    /// <param name="index">Which tone.</param>
    /// <param name="color">The new color. How see-through the tone is does not change.</param>
    public ColorGroup WithTone(int index, Color color)
    {
        ColorTone[] tones = [.. Tones];
        tones[index] = tones[index] with { Color = color with { Alpha = tones[index].Color.Alpha } };
        return this with { Tones = tones, Pattern = [.. tones.Select(tone => tone.Color)] };
    }

    /// <summary>The main tone and those that are the same are exactly the new color, without rounding.</summary>
    private Color FindTone(int index, Color color)
    {
        Color main = Pattern[Main];
        Color tone = Pattern[index];

        if (HasSameColor(color, main))
        {
            return tone;
        }

        return HasSameColor(tone, main) ? color with { Alpha = tone.Alpha } : ToneShift.Shift(tone, main, color);
    }

    private static bool HasSameColor(Color one, Color other)
    {
        return one.Red == other.Red && one.Green == other.Green && one.Blue == other.Blue;
    }
}

/// <summary>One tone of a color.</summary>
/// <param name="Path">Where it is in the file, such as <c>materials/redRoof/dark</c>.</param>
/// <param name="Name">What people call it.</param>
/// <param name="Color">The color.</param>
internal sealed record ColorTone(string Path, string Name, Color Color);
