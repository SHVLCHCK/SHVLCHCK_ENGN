// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>
/// Where the picture that the places and sizes in a data file are for is on a real screen: as large as possible, and in the middle.
/// </summary>
/// <remarks>
/// Menus, lists and conversations use it by themselves. Use it for a screen of your own that is drawn with <c>frame.DrawOnScreen</c>, so
/// that it looks the same in every window.
/// </remarks>
/// <param name="Scale">How many pixels one unit of those sizes has.</param>
/// <param name="Origin">The top left corner of the picture, in pixels.</param>
public readonly record struct DesignFit(float Scale, Vector2 Origin)
{
    /// <summary>Finds where the picture is.</summary>
    /// <param name="designWidth">The width of the picture that the places and sizes are for, such as 1280.</param>
    /// <param name="designHeight">The height of that picture, such as 720.</param>
    /// <param name="screen">The size of the real picture, from <c>frame.ScreenSize</c> or <c>input.ScreenSize</c>.</param>
    /// <returns>Where the picture is.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the width or the height is not above 0.</exception>
    public static DesignFit Create(float designWidth, float designHeight, ScreenSize screen)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(designWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(designHeight);
        Vector2 design = new(designWidth, designHeight);
        Vector2 pixels = new(screen.Width, screen.Height);
        float scale = MathF.Min(pixels.X / design.X, pixels.Y / design.Y);
        return new DesignFit(scale, (pixels - (design * scale)) / 2f);
    }

    /// <summary>Finds the pixel of a place in the picture.</summary>
    /// <param name="place">The place, from the top left corner of the picture. Y points down.</param>
    /// <returns>The pixel, from the top left corner of the screen.</returns>
    public Vector2 ToScreen(Vector2 place)
    {
        return Origin + (place * Scale);
    }

    /// <summary>Finds the place in the picture of a pixel, such as the one below the mouse.</summary>
    /// <param name="pixel">The pixel, from the top left corner of the screen.</param>
    /// <returns>The place, from the top left corner of the picture. Y points down.</returns>
    public Vector2 FromScreen(Vector2 pixel)
    {
        return (pixel - Origin) / Scale;
    }
}
