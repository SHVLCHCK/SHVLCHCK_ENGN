// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Lightning that lights the clouds of a <see cref="Sky"/> from inside for a moment. Use it with <see cref="Sky.Flash"/>.</summary>
/// <remarks>
/// A game says in each step how strong it is. Nobody should see more than three flashes in a second, because more can harm people.
/// A sky without <see cref="Sky.Clouds"/> shows none.
/// </remarks>
public sealed class SkyFlash
{
    /// <summary>Gets or sets the way from the viewer to its middle. The length makes no difference.</summary>
    /// <exception cref="ArgumentException">Thrown when the way has no length, or when a part of it is not an ordinary number.</exception>
    public Vector3 Toward
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Toward));

            if (value.LengthSquared() < 0.000001f)
            {
                throw new ArgumentException("The way to the flash has no length. Give for example new Vector3(0f, 0.4f, -1f).", nameof(Toward));
            }

            field = Vector3.Normalize(value);
        }
    } = Vector3.Normalize(new Vector3(0f, 0.4f, -1f));

    /// <summary>Gets or sets its color. The alpha makes no difference.</summary>
    public Color Color { get; set; } = new(0.78f, 0.84f, 1f);

    /// <summary>Gets or sets how bright it is now. 0 is none, and 1 makes the nearest clouds almost white.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Strength));
            field = value;
        }
    }

    /// <summary>Gets or sets how wide its light reaches, in degrees from its middle to where about a third is left.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Degrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Degrees));
            field = value;
        }
    } = 28f;
}
