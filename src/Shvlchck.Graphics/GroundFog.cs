// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Fog that lies on the ground and in hollows, and gets thinner with the height. Use it with <see cref="Frame.UseGroundFog"/>.</summary>
/// <remarks>
/// It is different from a <see cref="Haze"/>, which is equally dense everywhere. A picture can have both. The fog is laid over the finished world,
/// so it also covers sprites and water, but something see-through gets as much of it as what is behind it.
/// </remarks>
public sealed class GroundFog
{
    /// <summary>Gets or sets the color, or null for that of the horizon of the <see cref="Sky"/>. The alpha makes no difference.</summary>
    public Color? Color { get; set; }

    /// <summary>Gets or sets up to which height it is fully dense, as a Y of the world. A valley below it is full of fog.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Top
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Top));
            field = value;
        }
    }

    /// <summary>Gets or sets how far above <see cref="Top"/> it is half as dense. At twice as far, a quarter is left.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float FadeHeight
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(FadeHeight));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets on which way through the dense fog half of a color is gone, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HalfDistance
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HalfDistance));
            field = value;
        }
    } = 12f;

    /// <summary>Gets or sets how much of a color the fog takes at most, from 0 for none to 1. Lower it to let the fog go away slowly.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Strength));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how uneven it is, from 0 for the same everywhere to 1 for banks with clear air between them.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Lumps
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Lumps));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets how wide such a bank is, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float LumpSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(LumpSize));
            field = value;
        }
    } = 9f;

    /// <summary>Gets or sets how far the fog has moved along X and Z. Add a little in each step for a slow wind.</summary>
    /// <exception cref="ArgumentException">Thrown when a part is not an ordinary number.</exception>
    public Vector2 Offset
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Offset));
            field = value;
        }
    }
}
