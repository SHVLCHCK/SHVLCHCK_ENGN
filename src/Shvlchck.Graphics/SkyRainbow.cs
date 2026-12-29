// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A rainbow on a <see cref="Sky"/>. Use it with <see cref="Sky.Rainbow"/>.</summary>
/// <remarks>
/// It always stands opposite the <see cref="Sky.Sun"/>, as a real one does, so the sky needs a sun. The lower the sun is, the more of the bow is seen.
/// With the sun higher than 42 degrees, there is nothing of it above the horizon.
/// </remarks>
public sealed class SkyRainbow
{
    /// <summary>Gets or sets how strong its colors are, from 0 for none to 1. A second, weaker bow stands around a strong one.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Strength));
            field = value;
        }
    } = 0.6f;
}
