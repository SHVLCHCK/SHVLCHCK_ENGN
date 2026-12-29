// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// One or two patterns, where they are seen, how they move, and how much of them has grown. A <see cref="PatternPainting"/> puts them on a flat
/// piece, a ball or a band, and a <see cref="Silhouette"/> on a figure.
/// </summary>
/// <remarks>All of them can be mixed with each other. None has a seam on a ball.</remarks>
/// <param name="Form">The first pattern.</param>
public readonly record struct MixedPattern(PatternForm Form)
{
    /// <summary>Gets the second pattern.</summary>
    public PatternForm Second { get; init; }

    /// <summary>Gets how the two come together.</summary>
    public PatternMix Mix { get; init; }

    /// <summary>Gets where they are seen. A figure and a band do not use it.</summary>
    public PatternMask Mask { get; init; }

    /// <summary>
    /// Gets how often the pattern comes again between the middle and the edge, or how many points, rays or arms it has. On a figure, it is how
    /// often it comes in one unit of the world, and on a band how often in the length of half its width.
    /// </summary>
    public float Repeat { get; init; } = 3f;

    /// <summary>Gets the same for the second one.</summary>
    public float SecondRepeat { get; init; } = 3f;

    /// <summary>Gets how fast the pattern moves to the right and up, in halves of its size each second. The second one moves the other way, and slower.</summary>
    public Vector2 Flow { get; init; }

    /// <summary>Gets how fast the pattern turns, in radians each second and counterclockwise. The second one turns the other way, and slower.</summary>
    public float Spin { get; init; }

    /// <summary>Gets how much the pattern gets larger and smaller again and again, from 0 to 1.</summary>
    public float Stretch { get; init; }

    /// <summary>Gets how much the pattern swings like something under water, from 0 to 1.</summary>
    public float Wobble { get; init; }

    /// <summary>Gets how much of it is there, from 0 for nothing to 1 for all of it. While it grows or goes, its border shines.</summary>
    public float Grown { get; init; } = 1f;

    /// <summary>Gets which places come first when it grows.</summary>
    public PatternGrowth Growth { get; init; }

    /// <summary>Gets how much of the color is also seen between the lines of the pattern, from 0 to 1.</summary>
    public float Fill { get; init; }

    /// <summary>Gets how wide the ring of <see cref="PatternMask.Ring"/> is, or the bright middle of a band, as a part of the way to the edge.</summary>
    public float RingWidth { get; init; } = 0.3f;

    internal void ThrowIfImpossible()
    {
        ThrowIfUnknown(Form, nameof(Form));
        ThrowIfUnknown(Second, nameof(Second));
        ThrowIfUnknown(Mix, nameof(Mix));
        ThrowIfUnknown(Mask, nameof(Mask));
        ThrowIfUnknown(Growth, nameof(Growth));
        NumberCheck.ThrowIfNotAboveZero(Repeat, nameof(Repeat));
        NumberCheck.ThrowIfNotAboveZero(SecondRepeat, nameof(SecondRepeat));
        NumberCheck.ThrowIfNotFinite(Flow.X, nameof(Flow));
        NumberCheck.ThrowIfNotFinite(Flow.Y, nameof(Flow));
        NumberCheck.ThrowIfNotFinite(Spin, nameof(Spin));
        NumberCheck.ThrowIfNotPart(Stretch, nameof(Stretch));
        NumberCheck.ThrowIfNotPart(Wobble, nameof(Wobble));
        NumberCheck.ThrowIfNotPart(Grown, nameof(Grown));
        NumberCheck.ThrowIfNotPart(Fill, nameof(Fill));
        NumberCheck.ThrowIfNotPart(RingWidth, nameof(RingWidth));
    }

    private static void ThrowIfUnknown<T>(T value, string name)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentException($"{name} is {value}, but it must be one of the names of {typeof(T).Name}.", name);
        }
    }
}
