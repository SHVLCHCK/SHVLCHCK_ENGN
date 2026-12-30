// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>Stars on a <see cref="Sky"/>, always the same ones. Use them with <see cref="Sky.Stars"/>.</summary>
/// <remarks>They are never smaller than a pixel, so that they do not flicker when the camera turns.</remarks>
public sealed class SkyStars
{
    /// <summary>Gets or sets how bright they are. 0 hides them, and 1 is a clear night.</summary>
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

    /// <summary>Gets or sets how many there are, from 0 for none to 1 for a sky far from any town.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Amount
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Amount));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets how much they twinkle, from 0 for not at all to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Twinkle
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Twinkle));
            field = value;
        }
    } = 0.4f;

    /// <summary>Gets or sets how bright the band of the Milky Way is, from 0 for none to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float MilkyWay
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(MilkyWay));
            field = value;
        }
    } = 0.4f;

    /// <summary>Gets or sets how all of them are turned together. <see cref="TimeOfDay"/> turns them around the same axis as the sun.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is no rotation.</exception>
    public Quaternion Rotation
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotRotation(value, nameof(Rotation));
            field = Quaternion.Normalize(value);
        }
    } = Quaternion.Identity;
}
