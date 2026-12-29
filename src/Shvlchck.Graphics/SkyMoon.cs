// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A moon that is painted on a <see cref="Sky"/>, with its dark spots and its phase. Use it with <see cref="Sky.Moon"/>.</summary>
/// <remarks>It lights nothing by itself. Give the same <see cref="Direction"/> to a <see cref="Light"/>, or let a <see cref="TimeOfDay"/> do both.</remarks>
public sealed class SkyMoon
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
    } = Vector3.Normalize(new Vector3(-0.5f, -0.6f, 0.8f));

    /// <summary>Gets or sets its color. The alpha makes no difference.</summary>
    public Color Color { get; set; } = new(0.95f, 0.94f, 0.88f);

    /// <summary>Gets or sets how bright it is. 1 is white, and 0 hides it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Brightness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Brightness));
            field = value;
        }
    } = 1f;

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
    } = 3f;

    /// <summary>Gets or sets its phase, from 0 for a new moon over 0.5 for a full one to 1 for the next new moon.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Phase
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Phase));
            field = value;
        }
    } = 0.5f;
}
