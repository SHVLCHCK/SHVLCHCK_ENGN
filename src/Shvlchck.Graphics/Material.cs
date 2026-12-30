// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What a thing is made of, such as metal, glass or wood. Give it to <see cref="MeshInstance.Material"/>.</summary>
/// <remarks>
/// A new one is a white, dull thing. The sun and the lamps shine on it, and it mirrors the sky, or what is around it with
/// <see cref="Frame.UseSurroundings"/>.<br/>
/// Every number can change at any time, and many things can share one material. The frame copies it when it draws a thing.
/// </remarks>
public sealed class Material
{
    /// <summary>Gets or sets the color. For metal, it is the color of what the metal mirrors. The alpha makes no difference.</summary>
    /// <remarks>The texture and <see cref="MeshInstance.Tint"/> change it too.</remarks>
    public Color Color { get; set; } = Color.White;

    /// <summary>Gets or sets how rough the surface is, from 0 for a mirror to 1 for chalk. Rough things mirror softly.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Roughness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Roughness));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets how much of it is metal, from 0 to 1. Metal has no color of its own, it only mirrors in its color.</summary>
    /// <remarks>Real things are one or the other. What is in between looks like metal under dust.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Metalness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Metalness));
            field = value;
        }
    }

    /// <summary>Gets or sets how much of it has a clear, smooth coat, such as the varnish on wood or the paint of a car, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Coat
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Coat));
            field = value;
        }
    }

    /// <summary>Gets or sets the color that the thing shines in by itself. With cracks and lava, only the cracks do.</summary>
    public Color GlowColor { get; set; } = new(1f, 0.45f, 0.1f);

    /// <summary>Gets or sets how strongly it shines by itself. 0 is not at all, and 1 has its color even in the dark.</summary>
    /// <remarks>
    /// More than 1 needs <see cref="Frame.UseBrightLight"/>, which also makes it dazzle. It lights nothing else. Put a <see cref="Lamp"/> beside
    /// it for that.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1000.</exception>
    public float GlowStrength
    {
        get;
        set
        {
            BrightLight.ThrowIfNotBrightness(value, nameof(GlowStrength));
            field = value;
        }
    }

    /// <summary>Gets or sets what covers it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no such pattern.</exception>
    public MaterialPattern Pattern
    {
        get;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Pattern), value, "There is no such pattern.");
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the second color of the pattern. A plain material does not use it. The alpha makes no difference.</summary>
    public Color PatternColor { get; set; } = new(0.4f, 0.4f, 0.4f);

    /// <summary>Gets or sets how strongly the colors of the pattern differ, from 0 for not at all to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float PatternStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(PatternStrength));
            field = value;
        }
    } = 1f;

    /// <summary>
    /// Gets or sets how large the pattern is, in units of the world: a ring of wood, a scratch, a pebble, the height of a row of stones, a
    /// plate between cracks, or a bump.
    /// </summary>
    /// <remarks>It stays that large when the thing is scaled.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float PatternSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(PatternSize));
            field = value;
        }
    } = 0.1f;

    /// <summary>Gets or sets how far the pattern is moved, in units of the world. Two things then do not look the same.</summary>
    /// <exception cref="ArgumentException">Thrown when a part is not an ordinary number.</exception>
    public Vector3 PatternOffset
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(PatternOffset));
            field = value;
        }
    }

    /// <summary>
    /// Gets or sets whether the pattern stays in its place in the world. It then goes on from one piece of the ground to the next. Without that,
    /// it moves and turns with the thing.
    /// </summary>
    public bool IsPatternInWorld { get; set; }

    /// <summary>Gets or sets how deep the bumps of the pattern are. 0 is smooth, and 1 is usual.</summary>
    /// <remarks>Light and mirrors see them. The outline of the thing stays as it is, and bumps throw no shadow.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Bumps
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Bumps));
            field = value;
        }
    }

    /// <summary>Gets or sets how wet it is, from 0 for dry to 1. Wet things are darker and smoother, and water fills their low places.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Wetness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Wetness));
            field = value;
        }
    }

    /// <summary>Gets or sets how much time went by, in seconds. Only lava moves with it.</summary>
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

    /// <summary>Gets or sets how clear it is, from 0 for solid to 1 for glass. <see cref="Color"/> is then the color of the light behind it.</summary>
    /// <remarks>
    /// Anything above 0 needs a perspective camera, throws no shadow, and shows neither its back nor what is inside. Only what is on the picture
    /// already can be seen through it, so its layer and distance decide what that is.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Clearness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Clearness));
            field = value;
        }
    }

    /// <summary>
    /// Gets or sets how thick the glass is, in units of the world. A solid ball is as thick as it is wide, and a bottle only as its wall.
    /// </summary>
    /// <remarks>Light that goes straight through that much glass gets the <see cref="Color"/>.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Thickness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Thickness));
            field = value;
        }
    } = 0.1f;

    /// <summary>Gets or sets how strongly glass bends what is behind it. 0 is not at all, 1 is glass, and 3 is diamond.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not a number from 0 to 3.</exception>
    public float Bending
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 0f, 3f, nameof(Bending));
            field = value;
        }
    } = 1f;
}
