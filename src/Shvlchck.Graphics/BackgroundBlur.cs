// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>Blurs what is far away, as the lens of a camera does. Use it with <see cref="Frame.UseBackgroundBlur"/>.</summary>
/// <remarks>Things that are nearer than <see cref="SharpUntil"/> stay sharp, and their colors do not get into the blur behind them.</remarks>
public sealed class BackgroundBlur
{
    /// <summary>Gets or sets how far away from the camera the blur begins, straight along the view and in units of the world.</summary>
    /// <remarks><see cref="Camera.GetDistance"/> gives the distance of a place, such as that of the player.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the distance is not an ordinary number above 0.</exception>
    public float SharpUntil
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SharpUntil));
            field = value;
        }
    } = 10f;

    /// <summary>
    /// Gets or sets how strong it is, from 0 for none to 1. A point that is twice as far away as <see cref="SharpUntil"/> gets half of it, and
    /// only something infinitely far away gets all of it.
    /// </summary>
    /// <remarks>A strong blur makes a world look like a small model.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Strength));
            field = value;
        }
    } = 0.4f;
}
