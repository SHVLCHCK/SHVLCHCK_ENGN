// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Clouds that are painted on a <see cref="Sky"/> and move with <see cref="Sky.Seconds"/> or a <see cref="Wind"/>. Use them with <see cref="Sky.Clouds"/>.</summary>
/// <remarks>
/// They are flat pictures very far away, so nobody can fly through them, and they throw no shadows. Their side toward the
/// <see cref="Sky.Sun"/> is brighter, or toward the <see cref="Sky.Moon"/> when there is no sun above the horizon.
/// </remarks>
public sealed class SkyClouds
{
    /// <summary>Gets or sets how much of the sky they cover, from 0 for a clear one to 1 for one without a gap.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Cover
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Cover));
            field = value;
        }
    } = 0.45f;

    /// <summary>Gets or sets how large they are. 1 is the usual size, and 2 twice as wide.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Size
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Size));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how soft they are, from 0 for heaps with a clear edge to 1 for thin veils.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Softness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Softness));
            field = value;
        }
    } = 0.2f;

    /// <summary>Gets or sets how thick they are, from 0 for clouds that one sees through to 1 for heavy ones with a dark middle.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Thickness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Thickness));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets the color of the side that has light. The alpha makes no difference.</summary>
    public Color Color { get; set; } = Color.White;

    /// <summary>Gets or sets the color of the side without light. The alpha makes no difference.</summary>
    public Color ShadeColor { get; set; } = new(0.68f, 0.73f, 0.8f);

    /// <summary>Gets or sets how fast they move. 1 is a light wind, and 0 lets them stand still.</summary>
    /// <remarks>Change it only together with a new sky, because the clouds would jump. For a wind that changes, change how fast <see cref="Sky.Seconds"/> goes.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Speed
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Speed));
            field = value;
        }
    } = 1f;

    /// <summary>
    /// Gets or sets the wind that carries them, or null for clouds that move with <see cref="Sky.Seconds"/> toward <see cref="WindDegrees"/>. A wind of
    /// 4 units each second is as fast as the clouds are without one. They follow the wind when it changes, and never jump.
    /// </summary>
    public Wind? Wind { get; set; }

    /// <summary>Gets or sets where they move to without a <see cref="Wind"/>, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z).</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float WindDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(WindDegrees));
            field = value;
        }
    }
}
