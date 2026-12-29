// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What water looks like. Give it to <see cref="Water"/>. A new one is a clear lake on a day with little wind.</summary>
/// <remarks>Every number can change at any time. The frame copies them when it draws the water.</remarks>
public sealed class WaterLook
{
    /// <summary>The smallest picture in a mirror that makes sense, as a part of the whole picture.</summary>
    private const float SmallestMirror = 0.1f;

    /// <summary>Gets or sets the color of water that is so deep that nobody sees its ground. The alpha makes no difference.</summary>
    /// <remarks>
    /// It also says which light the water takes away first. In blue and green water, red goes first, and in brown water blue does.
    /// </remarks>
    public Color DeepColor { get; set; } = new(0.03f, 0.2f, 0.24f);

    /// <summary>Gets or sets the way through the water on which half of the light gets lost, in units of the world.</summary>
    /// <remarks>A clear lake has 2 or more, and a muddy pond 0.1.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float ClearDistance
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(ClearDistance));
            field = value;
        }
    } = 1.5f;

    /// <summary>Gets or sets how strongly the water mirrors, from 0 for not at all to 1 as real water does.</summary>
    /// <remarks>With 0, the world is not drawn a second time for the mirror.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Mirror
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Mirror));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how wide and high the picture in the mirror is, as a part of the whole picture, from 0.1 to 1.</summary>
    /// <remarks>
    /// With 0.5 it has a quarter of the pixels, which ripples hide. Very calm water needs more. When several waters share a mirror, the first
    /// one that is drawn decides.
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown when the value is not a number from 0.1 to 1.</exception>
    public float MirrorSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, SmallestMirror, 1f, nameof(MirrorSize));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets how steep the ripples are, from 0 for water like glass to 1 for a windy day.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float RippleStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(RippleStrength));
            field = value;
        }
    } = 0.3f;

    /// <summary>Gets or sets how long the largest ripples are, in units of the world. There are smaller ones on them.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float RippleSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(RippleSize));
            field = value;
        }
    } = 1.2f;

    /// <summary>Gets or sets how fast the ripples run. 1 is as fast as real ones in a world where a unit is a meter, and 0 stops them.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float RippleSpeed
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(RippleSpeed));
            field = value;
        }
    } = 0.7f;

    /// <summary>Gets or sets how much the wind comes in gusts, from 0 for the same ripples everywhere to 1 for places that are quite smooth.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Gusts
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Gusts));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets how wide a gust is, in units of the world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float GustSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(GustSize));
            field = value;
        }
    } = 9f;

    /// <summary>Gets or sets how much ripples and rings bend what is seen through the water, from 0 for not at all to 1 as real water does.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Bending
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Bending));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how strongly the sun and the lamps glitter on the water. 0 is not at all, and 1 as on real water.</summary>
    /// <remarks>Without <see cref="Frame.UseBrightLight"/>, nothing gets brighter than white.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Glitter
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Glitter));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how deep the water is where its edge has faded in, in units of the world. 0 gives the shore a hard line.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float ShoreDepth
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(ShoreDepth));
            field = value;
        }
    } = 0.08f;

    /// <summary>
    /// Gets or sets how strong the net of light is that the sun makes on the ground through the ripples and rings. 0 is none, and 1 as in a
    /// real pool.
    /// </summary>
    /// <remarks>It gets weaker with the depth and is not in the shade. With 0, still water costs nothing more.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float LightPatterns
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(LightPatterns));
            field = value;
        }
    }

    /// <summary>Gets or sets how much foam a sea and a river have. 0 is none, and 1 is usual. Still water has none.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Foam
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Foam));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the color of foam. The alpha makes no difference.</summary>
    public Color FoamColor { get; set; } = new(0.95f, 0.97f, 0.98f);

    /// <summary>Gets or sets the color of the light that comes through the crests of a sea. Black is none. The alpha makes no difference.</summary>
    public Color CrestColor { get; set; } = new(0.1f, 0.5f, 0.45f);
}
