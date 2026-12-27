// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Grids;

/// <summary>What moves the view in one step, for <see cref="MapCamera.Step"/>.</summary>
public readonly record struct MapCameraInput
{
    /// <summary>Gets where the player steers the view. Each part is from -1 to 1, and Y points up.</summary>
    public Vector2 Steering { get; init; }

    /// <summary>
    /// Gets where the mouse is on the screen, in pixels from the top left, such as <c>input.MousePosition</c>. Leave it at null while
    /// the mouse must not move the view, such as while the player uses the keys.
    /// </summary>
    public Vector2? Mouse { get; init; }

    /// <summary>
    /// Gets a tile that has to be visible, or null. When it changes, the view goes there, until the player steers somewhere else.
    /// </summary>
    public GridPlace? TileToShow { get; init; }

    /// <summary>Gets whether the view goes on until this tile is in the middle, or as near to it as the map allows.</summary>
    public bool IsTileInMiddle { get; init; }

    /// <summary>Gets the size of the picture, which is <c>input.ScreenSize</c>. It is always needed.</summary>
    public required ScreenSize ScreenSize { get; init; }
}
