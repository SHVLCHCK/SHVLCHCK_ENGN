// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Loads maps that are seen from above, finds the named tiles on them, and shows them whole.</summary>
internal static class SpaceMaps
{
    /// <summary>Loads a map. Seen from above, it needs a wall on all four sides.</summary>
    public static TileMap LoadFromAbove(GameData data, string fileName, TileMapEntry entry)
    {
        TileMap map = TileMap.Load(data, fileName, entry);
        map.IsSolidAboveAndBelow = true;
        return map;
    }

    /// <summary>Loads a small map for a board game, whose rules keep a bit for each tile in one number.</summary>
    /// <exception cref="ShvlchckException">Thrown when the map has more tiles than a number has bits.</exception>
    public static TileMap LoadBoard(GameData data, string fileName, TileMapEntry entry)
    {
        const int MostTiles = 64;
        TileMap map = TileMap.Load(data, fileName, entry);
        int tiles = map.Columns * map.Rows;
        return tiles <= MostTiles ? map : throw DataMistake.In(fileName, $"The map has {tiles} tiles, but at most {MostTiles} are possible.");
    }

    /// <summary>Gives the first tile with a mark.</summary>
    /// <exception cref="ShvlchckException">Thrown when the map has no such tile.</exception>
    public static TileMark FindTile(TileMap map, string mark, string fileName)
    {
        return map.FindMarks(mark).FirstOrDefault() ?? throw DataMistake.In(fileName, $"The map has no tile with the mark '{mark}'.");
    }

    /// <summary>Gives the feet of somebody who stands on the first tile with a mark.</summary>
    /// <exception cref="ShvlchckException">Thrown when the map has no such tile.</exception>
    public static Vector2 FindFeet(TileMap map, string mark, string fileName)
    {
        return FindTile(map, mark, fileName).BottomCenter;
    }

    /// <summary>Gives the first tile with a mark as a place on a grid.</summary>
    /// <exception cref="ShvlchckException">Thrown when the map has no such tile.</exception>
    public static GridPlace FindPlace(TileMap map, string mark, string fileName)
    {
        TileMark tile = FindTile(map, mark, fileName);
        return new GridPlace(tile.Column, tile.Row);
    }

    /// <summary>Gives the tile below the mouse, also one beside the map, or null when there is no mouse.</summary>
    public static GridPlace? FindPlaceBelowMouse(Camera camera, InputState input)
    {
        return input.MousePosition is Vector2 mouse && camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 found
            ? new GridPlace((int)MathF.Floor(found.X), (int)MathF.Floor(found.Y))
            : null;
    }

    /// <summary>Makes a camera that stands still and shows a whole map.</summary>
    public static Camera CreateStillCamera(float columns, float rows, float tilesAround)
    {
        return new Camera
        {
            Target = new Vector3(columns / 2f, rows / 2f, 0f),
            ViewHeight = rows + (2f * tilesAround),
            MinimumViewWidth = columns + 1f,
        };
    }

    /// <summary>Gives the mark of the tile at a place, or null when it has none.</summary>
    public static string? FindMark(TileMap map, Vector2 place)
    {
        (int column, int row) = ((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
        return map.Marks.FirstOrDefault(mark => mark.Column == column && mark.Row == row)?.Name;
    }
}
