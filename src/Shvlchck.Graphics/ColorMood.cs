// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Changes all colors of the world a little, to make them warmer, colder, paler or stronger. Use it with <see cref="WorldEffects.Mood"/>.</summary>
/// <param name="Tint">The color that every color is multiplied by. White changes nothing, and a pale orange is warm.</param>
/// <param name="Colorfulness">How strong the colors are. 1 changes nothing, 0 is gray, and more than 1 is stronger.</param>
/// <param name="Contrast">How far bright and dark are apart. 1 changes nothing, and 0 is one even gray.</param>
public readonly record struct ColorMood(Color Tint, float Colorfulness = 1f, float Contrast = 1f)
{
    /// <summary>Gets the mood that changes nothing.</summary>
    public static ColorMood None => new(Color.White);

    /// <summary>Goes from one mood to another. Raise the amount a little in each step for a slow change.</summary>
    /// <param name="from">The mood when <paramref name="amount"/> is 0.</param>
    /// <param name="to">The mood when <paramref name="amount"/> is 1.</param>
    /// <param name="amount">How far to go from the first mood to the second, from 0 to 1.</param>
    /// <returns>The mood in between.</returns>
    public static ColorMood Blend(ColorMood from, ColorMood to, float amount)
    {
        return new ColorMood(
            Color.Blend(from.Tint, to.Tint, amount),
            float.Lerp(from.Colorfulness, to.Colorfulness, amount),
            float.Lerp(from.Contrast, to.Contrast, amount));
    }

    internal void ThrowIfImpossible()
    {
        if (this == default)
        {
            throw new ArgumentException("The mood was never set, so everything would be black. Use ColorMood.None for no mood.");
        }

        NumberCheck.ThrowIfBelowZero(Colorfulness, nameof(Colorfulness));
        NumberCheck.ThrowIfBelowZero(Contrast, nameof(Contrast));
    }
}
