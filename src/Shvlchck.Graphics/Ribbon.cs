// 261230_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A band along a way, such as the light behind a rocket, or between two ways, such as the light behind a sword. Draw it with
/// <see cref="Frame.Draw(in Ribbon, ReadOnlySpan{RibbonPoint})"/> or <see cref="Frame.Draw(in Ribbon, ReadOnlySpan{RibbonEdge})"/>.
/// </summary>
/// <remarks>A band along one way always shows its broad side to the camera. One between two ways lies where they are.</remarks>
public readonly record struct Ribbon()
{
    /// <summary>Gets the color of its middle. Less alpha gives it less of that.</summary>
    public Color HotColor { get; init; } = Color.White;

    /// <summary>Gets how much it gives light by itself, from 0 to 1.</summary>
    public float Heat { get; init; } = 1f;

    /// <summary>Gets how bright its own light is. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around it is, from 0 for none to 1.</summary>
    public float Halo { get; init; }

    /// <summary>Gets how much its light covers what is behind it, from 0 to 1.</summary>
    public float LightCover { get; init; } = 0.5f;

    /// <summary>Gets how it is drawn. A <see cref="PaintingLook.PixelSize"/> makes no difference to a band along one way.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>
    /// Gets whether it is drawn before all other see-through things of its layer, for a line that lies on the ground below everybody.
    /// Those that say so cover each other in the order in which they were drawn. What is solid still hides them.
    /// </summary>
    public bool IsBelowOthers { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        NumberCheck.ThrowIfNotPart(LightCover, nameof(LightCover));
        Look.ThrowIfImpossible();
    }
}

/// <summary>One place of a <see cref="Ribbon"/> between two ways.</summary>
/// <param name="Inner">Where the inner way is, such as the handle of a sword.</param>
/// <param name="Outer">Where the outer way is, such as its tip.</param>
/// <param name="Color">The color. Its alpha is how much of the band is seen.</param>
public readonly record struct RibbonEdge(Vector3 Inner, Vector3 Outer, Color Color)
{
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Inner, nameof(Inner));
        NumberCheck.ThrowIfNotFinite(Outer, nameof(Outer));
    }
}

/// <summary>One place on the way of a <see cref="Ribbon"/>.</summary>
/// <param name="Position">Where it is.</param>
/// <param name="Width">How wide the band is there, in units of the world.</param>
/// <param name="Color">The color at the edge of the band. Its alpha is how much of it is seen.</param>
public readonly record struct RibbonPoint(Vector3 Position, float Width, Color Color)
{
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfBelowZero(Width, nameof(Width));
    }
}
