// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A <see cref="Relief"/> with its colors, for data files. Several of them on top of each other make a button or a frame, such as a shadow, a stone and a
/// rim of metal.
/// </summary>
public sealed record RaisedPart
{
    /// <summary>Gets what it is made of and what form it has.</summary>
    [DataValue("What it is made of and what form it has. All lengths are in the same unit as the thing to which it belongs.")]
    public required ReliefLook Look { get; init; }

    /// <summary>Gets its color.</summary>
    [DataValue("Its color. The alpha of glass, light and shadow says how much one sees of it.")]
    public required Color Color { get; init; }

    /// <summary>Gets the color of its pattern, or null for black.</summary>
    [DataValue("The color of its pattern. Left out, it is black.")]
    public Color? SecondColor { get; init; }

    /// <summary>Gets the color in which its pattern glows, or null for white.</summary>
    [DataValue("The color in which its pattern glows. Left out, it is white.")]
    public Color? GlowColor { get; init; }

    /// <summary>Gets how much farther it goes to each side than the thing to which it belongs, or null for not at all.</summary>
    [DataValue("How much farther it goes to each side than the thing to which it belongs. Below 0 it is smaller. Left out, it is as large.", Minimum = -1000, Maximum = 1000)]
    public float? Margin { get; init; }

    /// <summary>Gets how far it lies below its place, such as a shadow, or null for not at all.</summary>
    [DataValue("How far it lies below its place, such as a shadow. Left out, it does not.", Minimum = -1000, Maximum = 1000)]
    public float? Down { get; init; }

    /// <summary>Gives it for a thing of some size. Say with <c>with</c> where it is.</summary>
    /// <param name="size">The width and height of the thing, without the margin, in the unit of the look.</param>
    /// <param name="scale">How many units of the world, or pixels on the screen, one unit of the look is.</param>
    /// <returns>The relief. Its size is never below 0.</returns>
    public Relief CreateRelief(Vector2 size, float scale = 1f)
    {
        return new Relief(Look, Vector2.Max(size + new Vector2(2f * (Margin ?? 0f)), Vector2.Zero) * scale)
        {
            Scale = scale,
            Color = Color,
            SecondColor = SecondColor ?? Color.Black,
            GlowColor = GlowColor ?? Color.White,
        };
    }
}
