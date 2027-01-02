// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The part of the map that the page shows, in whole pixels, so that the dots of pixel art stay squares.</summary>
/// <param name="Area">Where it is on the screen.</param>
/// <param name="TilePixels">How many pixels of the screen a tile is wide and high.</param>
internal readonly record struct MapWindow(ScreenArea Area, int TilePixels)
{
    private int Left => FindStart(MapDrawing.Middle.X, Area.Width, MapDrawing.Columns);

    private int Bottom => FindStart(MapDrawing.Middle.Y, Area.Height, MapDrawing.Rows);

    /// <summary>The place of the map in the middle of the window, in tiles.</summary>
    public Vector2 Target => new Vector2(Left + (Area.Width / 2f), Bottom + (Area.Height / 2f)) / TilePixels;

    /// <summary>How many tiles are above each other in the window.</summary>
    public float ViewHeight => Area.Height / TilePixels;

    /// <summary>Finds the size of a tile with which enough of the map can be seen, and centers the map in the room.</summary>
    /// <param name="room">The room for the map, in pixels.</param>
    /// <param name="isPixelArt">Whether it is enlarged only by whole numbers.</param>
    /// <param name="pixelsPerTile">How many pixels a tile has in the pictures.</param>
    /// <param name="settings">How many tiles should be seen.</param>
    public static MapWindow Find(ScreenArea room, bool isPixelArt, int pixelsPerTile, MapSettings settings)
    {
        float fits = MathF.Min(room.Width / settings.TilesWide, room.Height / settings.TilesHigh);

        // Half a tile is a whole number of pixels too, because a ground is drawn in quarters. Smooth pictures never get larger than they are.
        int tile = isPixelArt
            ? Math.Max(1, (int)(fits / pixelsPerTile)) * pixelsPerTile
            : Math.Clamp((int)(fits / 2f) * 2, 2, pixelsPerTile);
        float width = MathF.Min(MathF.Floor(room.Width), MapDrawing.Columns * tile);
        float height = MathF.Min(MathF.Floor(room.Height), MapDrawing.Rows * tile);
        float left = MathF.Round(room.Left + ((room.Width - width) / 2f));
        float top = MathF.Round(room.Top + ((room.Height - height) / 2f));
        return new MapWindow(new ScreenArea(left, top, width, height), tile);
    }

    /// <summary>Finds the tile at a place on the screen, or null beside the map.</summary>
    public MapTile? FindTile(Vector2 place)
    {
        return Area.Contains(place)
            ? new MapTile((int)((place.X - Area.Left + Left) / TilePixels), (int)((Area.Bottom - place.Y + Bottom) / TilePixels))
            : null;
    }

    /// <summary>Gives the place of a tile on the screen. A part of it can be outside of the window.</summary>
    public ScreenArea FindArea(MapTile tile)
    {
        return new ScreenArea(
            Area.Left + (tile.Column * TilePixels) - Left, Area.Bottom + Bottom - ((tile.Row + 1) * TilePixels), TilePixels, TilePixels);
    }

    /// <summary>Gives the nearest tile that can be seen whole.</summary>
    public MapTile KeepInside(MapTile tile)
    {
        return new MapTile(KeepInside(tile.Column, Left, Area.Width), KeepInside(tile.Row, Bottom, Area.Height));
    }

    private int KeepInside(int tile, int start, float length)
    {
        int first = (int)MathF.Ceiling((float)start / TilePixels);
        int last = (int)((start + length) / TilePixels) - 1;
        return Math.Clamp(tile, first, Math.Max(first, last));
    }

    private int FindStart(float middle, float length, int tiles)
    {
        return Math.Clamp((int)MathF.Round((middle * TilePixels) - (length / 2f)), 0, (tiles * TilePixels) - (int)length);
    }
}
