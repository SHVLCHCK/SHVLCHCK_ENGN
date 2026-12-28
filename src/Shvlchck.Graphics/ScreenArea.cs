// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A rectangle on the screen, in pixels from the top left corner. Y points down.</summary>
/// <param name="Left">Where the left side is.</param>
/// <param name="Top">Where the top is.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct ScreenArea(float Left, float Top, float Width, float Height)
{
    /// <summary>Gets where the right side is.</summary>
    public float Right => Left + Width;

    /// <summary>Gets where the bottom is.</summary>
    public float Bottom => Top + Height;

    /// <summary>Gets the middle.</summary>
    public Vector2 Center => new(Left + (Width / 2f), Top + (Height / 2f));

    /// <summary>Gets whether nothing fits into it.</summary>
    public bool IsEmpty => !(Width > 0f && Height > 0f);

    /// <summary>Creates a rectangle from its sides.</summary>
    /// <param name="left">Where the left side is.</param>
    /// <param name="top">Where the top is.</param>
    /// <param name="right">Where the right side is.</param>
    /// <param name="bottom">Where the bottom is.</param>
    /// <returns>The rectangle.</returns>
    public static ScreenArea FromSides(float left, float top, float right, float bottom)
    {
        return new ScreenArea(left, top, right - left, bottom - top);
    }

    /// <summary>Says whether a place is inside.</summary>
    /// <param name="place">The place, such as that of the mouse.</param>
    /// <returns>True when it is inside or on the left or top side.</returns>
    public bool Contains(Vector2 place)
    {
        return place.X >= Left && place.X < Right && place.Y >= Top && place.Y < Bottom;
    }

    /// <summary>Finds what two rectangles have in common.</summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns>The common part. It is empty when there is none.</returns>
    public ScreenArea Intersect(ScreenArea other)
    {
        float left = Math.Max(Left, other.Left);
        float top = Math.Max(Top, other.Top);
        return new ScreenArea(
            left, top, Math.Max(0f, Math.Min(Right, other.Right) - left), Math.Max(0f, Math.Min(Bottom, other.Bottom) - top));
    }

    /// <summary>Makes the rectangle smaller on every side, or larger with a number below 0.</summary>
    /// <param name="distance">How far each side moves inward.</param>
    /// <returns>The new rectangle. It is never smaller than nothing.</returns>
    public ScreenArea Shrink(float distance)
    {
        return new ScreenArea(
            Left + distance, Top + distance, Math.Max(0f, Width - (2f * distance)), Math.Max(0f, Height - (2f * distance)));
    }
}
