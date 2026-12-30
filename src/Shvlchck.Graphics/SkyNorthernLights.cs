// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Curtains of light that wave slowly over a night <see cref="Sky"/>. Use them with <see cref="Sky.NorthernLights"/>.</summary>
/// <remarks>They move with <see cref="Sky.Seconds"/>, and light nothing.</remarks>
public sealed class SkyNorthernLights
{
    /// <summary>Gets or sets how bright they are. 0 hides them.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Strength));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the color of their lower edge, where they are brightest. The alpha makes no difference.</summary>
    public Color LowColor { get; set; } = new(0.25f, 1f, 0.55f);

    /// <summary>Gets or sets the color high up, where they fade. The alpha makes no difference.</summary>
    public Color HighColor { get; set; } = new(0.6f, 0.3f, 1f);

    /// <summary>Gets or sets in which direction most of them are, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z).</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float TowardDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(TowardDegrees));
            field = value;
        }
    } = 90f;
}
