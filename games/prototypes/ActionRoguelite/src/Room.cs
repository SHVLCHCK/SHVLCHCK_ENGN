// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>A torch on a wall.</summary>
/// <param name="Place">The place of the map at the foot of the wall.</param>
/// <param name="AwayFromWall">The direction that points into the room, with a length of 1.</param>
internal readonly record struct Torch(Vector2 Place, Vector2 AwayFromWall);

/// <summary>A way out of a room, which goes through the wall at the back.</summary>
/// <param name="Left">Its first column.</param>
/// <param name="Row">Its row.</param>
/// <param name="Width">How many tiles wide it is.</param>
internal readonly record struct RoomExit(int Left, int Row, int Width)
{
    /// <summary>The middle of the threshold, where the room ends and the way begins.</summary>
    public Vector2 Threshold => new(Left + (Width / 2f), Row);

    /// <summary>Whether somebody stands in it.</summary>
    public bool Contains(Vector2 place)
    {
        return place.X >= Left && place.X <= Left + Width && place.Y >= Row;
    }
}

/// <summary>A room from a file, and what its marks mean.</summary>
internal sealed class Room
{
    /// <summary>The mark of the walls that break. They are not in the shapes of the room, because each of them goes away by itself.</summary>
    public const string SoftWallMark = "soft-wall";

    /// <summary>The mark of the places in the wall at the back where a way can lead on.</summary>
    public const string ExitMark = "way";

    private const string HeroineMark = "heroine";
    private const string TorchMark = "torch";
    private const string HeartMark = "heart";

    /// <summary>A room has one exit in the middle, or one at the left, one in the middle and one at the right.</summary>
    private const int MostExits = 3;

    /// <summary>The walls beside a tile in the order in which a torch chooses one: first the one that the viewer sees best.</summary>
    private static readonly (int Column, int Row)[] WallsToHangOn = [(0, 1), (-1, 0), (1, 0)];

    private readonly TileMap map;

    private Room(string name, RoomFile file, TileMap map, bool isMirrored)
    {
        Name = name;
        File = file;
        this.map = map;
        IsMirrored = isMirrored;
        Exits = FindExits(map);
    }

    /// <summary>The name of its file, without the folder and the ending.</summary>
    public string Name { get; }

    /// <summary>What the file says.</summary>
    public RoomFile File { get; }

    /// <summary>The path of its file in the data folder.</summary>
    public string FileName => GetFileName(Name);

    /// <summary>Whether left and right have changed sides.</summary>
    public bool IsMirrored { get; }

    /// <summary>Where she begins.</summary>
    public required Vector2 Start { get; init; }

    public required IReadOnlyList<Torch> Torches { get; init; }

    /// <summary>Where hearts lie from the beginning.</summary>
    public required IReadOnlyList<Vector2> Hearts { get; init; }

    /// <summary>All places where a way can lead on, from left to right.</summary>
    public IReadOnlyList<RoomExit> Exits { get; }

    /// <summary>The tiles with walls that break.</summary>
    public IEnumerable<TileMark> SoftWalls => Find(map, SoftWallMark);

    /// <summary>How many tiles wide and deep it is.</summary>
    public Vector2 Size => new(map.Columns, map.Rows);

    public static string GetFileName(string name)
    {
        return $"rooms/{name}.json";
    }

    /// <summary>Finds what keeps a promise, such as the chest.</summary>
    /// <param name="mark">The mark.</param>
    /// <returns>The middle of its tile, or null when the room has none.</returns>
    public Vector2? FindPlace(string mark)
    {
        // The pictures ask in every step, so this makes no garbage.
        for (int index = 0; index < map.Marks.Count; index++)
        {
            if (map.Marks[index].Name == mark)
            {
                return GetMiddle(map.Marks[index]);
            }
        }

        return null;
    }

    /// <summary>
    /// Chooses the exits for some ways, from left to right. One way goes through the middle, and two go through the outer exits. The others stay walls
    /// that nobody notices.
    /// </summary>
    /// <param name="ways">How many ways lead on.</param>
    public IReadOnlyList<RoomExit> ChooseExits(int ways)
    {
        return ways switch
        {
            0 => [],
            1 => [Exits[Exits.Count / 2]],
            2 => [Exits[0], Exits[^1]],
            _ => Exits,
        };
    }

    /// <summary>Makes a map for one visit, which may change it.</summary>
    public TileMap CreateMap()
    {
        return map.Copy();
    }

    /// <summary>Makes a map for the shapes of everything that always stays. Soft walls, things and open ways are not in it.</summary>
    /// <param name="ways">How many ways lead on.</param>
    public TileMap CreateMapForShapes(int ways)
    {
        TileMap open = map.Copy();

        foreach (TileMark mark in map.Marks.Where(mark => mark.Name == SoftWallMark || RoomKinds.PromisedMarks.Contains(mark.Name)))
        {
            open.SetShape(mark.Column, mark.Row, TileShape.Empty);
        }

        foreach (RoomExit exit in ChooseExits(ways))
        {
            SetOpen(open, exit, isOpen: true);
        }

        return open;
    }

    /// <summary>Opens a way in a map, or closes it.</summary>
    public static void SetOpen(TileMap map, RoomExit exit, bool isOpen)
    {
        for (int column = exit.Left; column < exit.Left + exit.Width; column++)
        {
            map.SetShape(column, exit.Row, isOpen ? TileShape.Empty : TileShape.Solid);
        }
    }

    /// <summary>Makes the same room with left and right on the other side.</summary>
    public Room Mirror()
    {
        return new Room(Name, File, MapMirror.Mirror(map), !IsMirrored)
        {
            Start = MapMirror.Mirror(Start, map.Columns),
            Torches =
            [
                .. Torches.Select(torch => new Torch(
                    MapMirror.Mirror(torch.Place, map.Columns), torch.AwayFromWall with { X = -torch.AwayFromWall.X })),
            ],
            Hearts = [.. Hearts.Select(heart => MapMirror.Mirror(heart, map.Columns))],
        };
    }

    /// <summary>Reads a room.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">Its name, such as <c>first</c> for <c>rooms/first.json</c>.</param>
    /// <param name="look">How rooms look. It says which other marks there are.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static Room Load(GameData data, string name, RoomLookFile look)
    {
        string fileName = GetFileName(name);
        RoomFile file = data.Read(fileName, RoomFile.Format);
        TileMap map = TileMap.Load(data, fileName, file.Map);

        // Outside of the map there is earth, on all sides.
        map.IsSolidAboveAndBelow = true;

        if (!RoomKinds.All.Contains(file.Kind))
        {
            throw DataMistake.In(fileName, $"There is no kind of room '{file.Kind}'. There are: {string.Join(", ", RoomKinds.All)}.");
        }

        foreach (TileMark mark in map.Marks)
        {
            if (mark.Name is not (HeroineMark or TorchMark or HeartMark or SoftWallMark or ExitMark)
                && !RoomKinds.PromisedMarks.Contains(mark.Name)
                && !look.HasKind(mark.Name))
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

        Room room = new(name, file, map, isMirrored: false)
        {
            Start = GetMiddle(starts[0]),
            Torches = [.. Find(map, TorchMark).Select(mark => HangOnWall(map, mark, fileName))],
            Hearts = [.. Find(map, HeartMark).Select(GetMiddle)],
        };
        ThrowIfExitIsWrong(room);
        return room;
    }

    private static void ThrowIfExitIsWrong(Room room)
    {
        if (room.Exits.Count is not (0 or 1 or MostExits))
        {
            throw DataMistake.In(
                room.FileName, $"It has {room.Exits.Count} places with the mark '{ExitMark}', but there have to be 0, 1 or {MostExits} of them, with a wall in between.");
        }

        if (Find(room.map, ExitMark).Any(tile => tile.Row != room.map.Rows - 1 || room.map.GetShape(tile.Column, tile.Row) != TileShape.Solid))
        {
            throw DataMistake.In(
                room.FileName, $"Every tile with the mark '{ExitMark}' has to be solid and in the first line of 'rows', which is the wall at the back.");
        }
    }

    /// <summary>Tiles side by side are one exit.</summary>
    private static List<RoomExit> FindExits(TileMap map)
    {
        List<RoomExit> exits = [];

        foreach (TileMark tile in Find(map, ExitMark).OrderBy(tile => tile.Column))
        {
            if (exits.Count > 0 && exits[^1].Left + exits[^1].Width == tile.Column)
            {
                exits[^1] = exits[^1] with { Width = exits[^1].Width + 1 };
            }
            else
            {
                exits.Add(new RoomExit(tile.Column, tile.Row, 1));
            }
        }

        return exits;
    }

    private static IEnumerable<TileMark> Find(TileMap map, string name)
    {
        return map.Marks.Where(mark => mark.Name == name);
    }

    private static Vector2 GetMiddle(TileMark mark)
    {
        return mark.BottomCenter + (Vector2.UnitY / 2f);
    }

    /// <summary>A torch never hangs above a way, because there is no wall when the way is open.</summary>
    private static Torch HangOnWall(TileMap map, TileMark mark, string fileName)
    {
        foreach ((int column, int row) in WallsToHangOn)
        {
            (int wallColumn, int wallRow) = (mark.Column + column, mark.Row + row);

            if (map.GetShape(wallColumn, wallRow) == TileShape.Solid && !Find(map, ExitMark).Any(tile => (tile.Column, tile.Row) == (wallColumn, wallRow)))
            {
                Vector2 toWall = new(column, row);
                return new Torch(GetMiddle(mark) + (toWall / 2f), -toWall);
            }
        }

        throw DataMistake.In(
            fileName, $"The torch in column {mark.Column} and row {mark.Row}, counted from the lower left corner, has no wall behind it or beside it.");
    }
}
