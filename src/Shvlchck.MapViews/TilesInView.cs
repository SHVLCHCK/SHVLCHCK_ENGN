// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>Finds the tiles that a picture shows.</summary>
public static class TilesInView
{
    /// <summary>Finds the tiles that a camera shows which looks straight at the map.</summary>
    /// <param name="view">The camera.</param>
    /// <param name="screen">The size of the screen, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>All tiles of which at least a part can be seen. Some of them can be outside of the map.</returns>
    public static TileRange Find(Camera view, Core.ScreenSize screen)
    {
        ArgumentNullException.ThrowIfNull(view);

        Vector2 middle = new(view.Target.X, view.Target.Y);
        Vector2 half = view.GetViewSize(screen) / 2f;
        return TileRange.Find(middle - half, middle + half);
    }
}
