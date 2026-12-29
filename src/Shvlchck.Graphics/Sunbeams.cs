// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>
/// Beams of light in the air, which are seen where something throws a shadow, such as below trees or behind a window. Use them with
/// <see cref="Frame.UseSunbeams"/>.
/// </summary>
/// <remarks>
/// They come from the <see cref="Light"/> of the picture, so they have its color and its strength, and they need its shadows. A light without
/// shadows, or nothing that throws one, only makes the air a little brighter. Lamps have no beams.
/// </remarks>
public sealed class Sunbeams
{
    /// <summary>Gets or sets how bright they are. 0 is none.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Strength));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets how far from the camera they are seen, in units of the world. A small number makes them finer.</summary>
    /// <remarks>Shadows end at <see cref="Light.ShadowDistance"/>. Beyond that there is only even light.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Reach
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Reach));
            field = value;
        }
    } = 40f;

    /// <summary>Gets or sets how much brighter they are when one looks toward the light, from 0 for the same from all sides to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float TowardLight
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(TowardLight));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets how uneven the air is, from 0 for clean air to 1 for clouds of dust that hang in the light.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Dust
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Dust));
            field = value;
        }
    }

    /// <summary>Gets or sets for how many seconds the dust has moved. Add the length of a step in each step.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Seconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Seconds));
            field = value;
        }
    }
}
