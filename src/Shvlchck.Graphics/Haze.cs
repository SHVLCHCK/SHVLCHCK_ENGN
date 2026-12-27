// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// The haze in the air, which takes the color from what is far away and gives it its own. Use it with <see cref="Frame.UseHaze"/>.
/// </summary>
/// <remarks>
/// It gets denser as real air does: every stretch of the same length halves what is left of a color. So there is no line at which
/// things disappear.
/// </remarks>
public sealed class Haze
{
    /// <summary>
    /// Gets or sets the color, or null for that of the horizon of the <see cref="Sky"/>. Without a sky, null is the color from
    /// <see cref="Frame.Clear"/>. The alpha makes no difference.
    /// </summary>
    public Color? Color { get; set; }

    /// <summary>Gets or sets how far from the camera the haze begins, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the distance is not an ordinary number of at least 0.
    /// </exception>
    public float StartDistance
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(StartDistance));
            field = value;
        }
    }

    /// <summary>Gets or sets how far behind <see cref="StartDistance"/> half of a color is gone. At twice as far, a quarter is left.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the distance is not an ordinary number above 0.
    /// </exception>
    public float HalfDistance
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HalfDistance));
            field = value;
        }
    } = 100f;

    /// <summary>
    /// Gets or sets how much of a color the haze takes at most, from 0 to 1. Below 1, far things stay visible in front of the sky.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float MostHaze
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(MostHaze));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1f);
            field = value;
        }
    } = 1f;
}
