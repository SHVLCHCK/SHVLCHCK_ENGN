// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>A color that flashes over the picture and fades. Give <see cref="GetColor"/> to <see cref="Graphics.WorldEffects.Flash"/>.</summary>
public sealed class ViewFlash
{
    private Color color = Color.White;
    private float strength;
    private float length;
    private float seconds;
    private float previousSeconds;

    /// <summary>Gets whether something of it is still seen.</summary>
    public bool IsFlashing => seconds < length;

    /// <summary>Begins what an effect wishes for. A weaker flash does not replace a stronger one that is still seen.</summary>
    /// <param name="wish">A wish of the kind <see cref="EffectWishKind.Flash"/>.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the wish is something else.
    /// </exception>
    public void Begin(in EffectWish wish)
    {
        if (wish.Kind != EffectWishKind.Flash)
        {
            throw new ArgumentException($"The effect wishes for {wish.Kind}, which is no flash.", nameof(wish));
        }

        if (wish.Strength <= GetStrength(seconds))
        {
            return;
        }

        color = wish.Color;
        strength = wish.Strength;
        length = wish.Seconds;
        seconds = 0f;
        previousSeconds = 0f;
    }

    /// <summary>Lets it fade. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds = MathF.Min(seconds + stepSeconds, length);
    }

    /// <summary>Ends it at once.</summary>
    public void Stop()
    {
        length = 0f;
        seconds = 0f;
        previousSeconds = 0f;
    }

    /// <summary>Gives the color that covers the picture now. Its alpha is 0 when there is no flash.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    /// <returns>The color.</returns>
    public Color GetColor(float blend)
    {
        return color with { Alpha = GetStrength(float.Lerp(previousSeconds, seconds, blend)) };
    }

    private float GetStrength(float moment)
    {
        float left = length > 0f ? 1f - (moment / length) : 0f;
        return strength * left * left;
    }
}
