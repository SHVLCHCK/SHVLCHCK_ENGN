// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>A torch on a wall.</summary>
/// <param name="Place">The place of the map at the foot of the wall.</param>
/// <param name="AwayFromWall">The direction that points into the room, with a length of 1.</param>
internal readonly record struct Torch(Vector2 Place, Vector2 AwayFromWall);

/// <summary>A room from a file, and what its marks mean.</summary>
internal sealed class Room
{
    private const string HeroineMark = "heroine";
    private const string TorchMark = "torch";
    private const string ClodMark = "clod";

    /// <summary>The walls beside a tile in the order in which a torch chooses one: first the one that the viewer sees best.</summary>
    private static readonly (int Column, int Row)[] WallsToHangOn = [(0, 1), (-1, 0), (1, 0)];

    private Room(TileMap map, Vector2 start, IReadOnlyList<Torch> torches, IReadOnlyList<Vector2> clods)
    {
        Map = map;
        Start = start;
        Torches = torches;
        Clods = clods;
    }

    public TileMap Map { get; }

    /// <summary>Where she begins.</summary>
    public Vector2 Start { get; }

    public IReadOnlyList<Torch> Torches { get; }

    /// <summary>Where clods stand.</summary>
    public IReadOnlyList<Vector2> Clods { get; }

    /// <summary>The middle of the map.</summary>
    public Vector2 Middle => new Vector2(Map.Columns, Map.Rows) / 2f;

    /// <summary>Reads a room.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">Its file, such as <c>rooms/first.json</c>.</param>
    /// <param name="look">How rooms look. It says which other marks there are.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static Room Load(GameData data, string fileName, RoomLookFile look)
    {
        TileMap map = TileMap.Load(data, fileName, data.Read(fileName, RoomFile.Format).Map);

        // Outside of the map there is earth, on all sides.
        map.IsSolidAboveAndBelow = true;

        foreach (TileMark mark in map.Marks)
        {
            if (mark.Name is not (HeroineMark or TorchMark or ClodMark) && !look.Look.Kinds.ContainsKey(mark.Name))
            {
                throw DataMistake.In(
                    fileName, $"Nothing is known about the mark '{mark.Name}'. Correct its name, or add it to 'kinds' in {RoomLookFile.FileName}.");
            }
        }

        TileMark[] starts = [.. Find(map, HeroineMark)];

        if (starts.Length != 1)
        {
            throw DataMistake.In(fileName, $"There are {starts.Length} tiles with the mark '{HeroineMark}', but she can begin only at one.");
        }

        return new Room(
            map,
            GetMiddle(starts[0]),
            [.. Find(map, TorchMark).Select(mark => HangOnWall(map, mark, fileName))],
            [.. Find(map, ClodMark).Select(GetMiddle)]);
    }

    private static IEnumerable<TileMark> Find(TileMap map, string name)
    {
        return map.Marks.Where(mark => mark.Name == name);
    }

    private static Vector2 GetMiddle(TileMark mark)
    {
        return mark.BottomCenter + (Vector2.UnitY / 2f);
    }

    private static Torch HangOnWall(TileMap map, TileMark mark, string fileName)
    {
        foreach ((int column, int row) in WallsToHangOn)
        {
            if (map.GetShape(mark.Column + column, mark.Row + row) == TileShape.Solid)
            {
                Vector2 toWall = new(column, row);
                return new Torch(GetMiddle(mark) + (toWall / 2f), -toWall);
            }
        }

        throw DataMistake.In(
            fileName, $"The torch in column {mark.Column} and row {mark.Row}, counted from the lower left corner, has no wall behind it or beside it.");
    }
}
