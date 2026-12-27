// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A sky behind everything, whose color changes from the horizon to the top. Use it with <see cref="Frame.UseSky"/>.</summary>
/// <remarks>
/// It turns with the camera and is infinitely far away. It takes the place of the color from <see cref="Frame.Clear"/>. No light
/// changes it.<br/>
/// A new sky is that of a clear day.
/// </remarks>
public sealed class Sky
{
    /// <summary>Gets or sets the color straight above. The sky is always solid, so the alpha makes no difference.</summary>
    public Color TopColor { get; set; } = new(0.25f, 0.5f, 0.85f);

    /// <summary>Gets or sets the color at the horizon. A <see cref="Haze"/> without a color of its own has this one.</summary>
    public Color HorizonColor { get; set; } = new(0.8f, 0.88f, 0.95f);

    /// <summary>Gets or sets the color straight below, where a game draws no ground.</summary>
    public Color GroundColor { get; set; } = new(0.55f, 0.6f, 0.62f);

    /// <summary>
    /// Gets or sets how many degrees above and below the horizon half of its color is gone. At twice as many degrees, a quarter is
    /// left.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not an ordinary number above 0.
    /// </exception>
    public float HorizonDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HorizonDegrees));
            field = value;
        }
    } = 12f;
}
