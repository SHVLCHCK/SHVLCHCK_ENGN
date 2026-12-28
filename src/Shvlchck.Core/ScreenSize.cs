// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>The size of the picture that a game draws.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct ScreenSize(int Width, int Height)
{
    /// <summary>Gets how many times wider than high the picture is.</summary>
    public float AspectRatio => (float)Width / Height;

    /// <summary>Gets how many pixels of the art make one unit of the world, or null when the picture is not pixel art.</summary>
    /// <remarks>
    /// The engine takes it from <see cref="GameFile.PixelArt"/> for every size that it gives to a game. The camera needs it to
    /// know how much of the world fits on the picture, so give the camera one of those sizes and not one that you made.
    /// </remarks>
    public int? ArtPixelsPerUnit { get; init; }

    /// <summary>Gets how much larger the system shows everything on this screen. It is 1.5 when Windows is set to 150 percent.</summary>
    /// <remarks>
    /// Sizes in pixels do not change with it. Programs with much small text multiply their sizes by it, and a game that fits its texts to
    /// the height of the picture does not need it.
    /// </remarks>
    public float DisplayScale { get; init; } = 1f;
}
