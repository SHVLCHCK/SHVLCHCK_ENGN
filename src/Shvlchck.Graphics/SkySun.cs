// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A sun that is painted on a <see cref="Sky"/>, with a glow around it. Use it with <see cref="Sky.Sun"/>.</summary>
/// <remarks>
/// It lights nothing by itself. Give the same <see cref="Direction"/> to a <see cref="Light"/>, or let a <see cref="TimeOfDay"/> do both. Clouds
/// and the rainbow of the same sky follow from where it is. Below the horizon, only its glow is seen.
/// </remarks>
public sealed class SkySun
{
    /// <summary>Gets or sets the way that its light travels, as <see cref="Light.Direction"/> does. The length makes no difference.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not a direction, such as when all its parts are 0.</exception>
    public Vector3 Direction
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotDirection(value, nameof(Direction));
            field = Vector3.Normalize(value);
        }
    } = Vector3.Normalize(new Vector3(0.4f, -1f, -0.5f));

    /// <summary>Gets or sets its color and that of its glow. The alpha makes no difference.</summary>
    public Color Color { get; set; } = new(1f, 0.95f, 0.85f);

    /// <summary>Gets or sets how many times brighter than white it is. Only a picture with <see cref="Frame.UseBrightLight"/> can show more than 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Brightness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Brightness));
            field = value;
        }
    } = 20f;

    /// <summary>Gets or sets how wide it is, in degrees. The real one has half a degree, which looks small on a screen.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Degrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Degrees));
            field = value;
        }
    } = 2f;

    /// <summary>Gets or sets how strong the glow around it is. 0 is none, and 1 is that of a clear day.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Glow
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Glow));
            field = value;
        }
    } = 1f;
}
