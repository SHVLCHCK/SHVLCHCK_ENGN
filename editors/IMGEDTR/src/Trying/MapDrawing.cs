// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What somebody drew on the map: the mark of every tile. It never changes, so undo can keep each version.</summary>
/// <remarks>The marks do not name a picture. So the same yard shows with every set, and comes back whole when a set without a gate was chosen in between.</remarks>
internal sealed class MapDrawing : IEquatable<MapDrawing>
{
    public const int Columns = 60;
    public const int Rows = 60;

    /// <summary>A piece of the set. All sets have this mark.</summary>
    public const string Fence = "fence";

    public const string GateShut = "gate-shut";
    public const string GateOpen = "gate-open";

    private const string Path = "path";

    private readonly string?[] marks;

    private MapDrawing(string?[] marks)
    {
        this.marks = marks;
    }

    public static MapDrawing Empty { get; } = new(new string?[Columns * Rows]);

    /// <summary>A yard with a gate in front and a path that leads to it, around the middle of the map.</summary>
    public static MapDrawing Yard { get; } = CreateYard();

    /// <summary>The middle of the yard, in tiles. The page shows the map around it.</summary>
    public static Vector2 Middle { get; } = new(Columns / 2f, Rows / 2f);

    /// <summary>Where a person stands in the yard, in tiles.</summary>
    public static Vector2 PlaceOfPerson { get; } = Middle + new Vector2(-2f, -0.5f);

    /// <summary>How many tiles are not empty.</summary>
    public int Count => marks.Count(mark => mark is not null);

    public string? this[int column, int row] => marks[(row * Columns) + column];

    /// <summary>Gives the same drawing with another mark at a tile.</summary>
    public MapDrawing With(MapTile tile, string? mark)
    {
        if (this[tile.Column, tile.Row] == mark)
        {
            return this;
        }

        string?[] changed = [.. marks];
        changed[(tile.Row * Columns) + tile.Column] = mark;
        return new MapDrawing(changed);
    }

    public bool Equals(MapDrawing? other)
    {
        return other is not null && (ReferenceEquals(this, other) || marks.AsSpan().SequenceEqual(other.marks));
    }

    public override bool Equals(object? other)
    {
        return Equals(other as MapDrawing);
    }

    public override int GetHashCode()
    {
        return Count;
    }

    private static MapDrawing CreateYard()
    {
        const int Left = (Columns / 2) - 5;
        const int Right = (Columns / 2) + 5;
        const int Front = (Rows / 2) - 3;
        const int Back = (Rows / 2) + 2;
        const int Gate = Columns / 2;
        string?[] marks = new string?[Columns * Rows];

        for (int row = 0; row <= Back; row++)
        {
            for (int column = Left; column <= Right; column++)
            {
                bool isEdge = row >= Front && (column is Left or Right || row is Front or Back);
                marks[(row * Columns) + column] = column == Gate && row == Front ? GateShut
                    : isEdge ? Fence
                    : column == Gate && row < Front ? Path
                    : null;
            }
        }

        return new MapDrawing(marks);
    }
}

/// <summary>A tile of the map. Row 0 is the lowest.</summary>
internal readonly record struct MapTile(int Column, int Row)
{
    /// <summary>Gives the tiles on the way to another one, with both ends. Each touches the next one with a side, so a fence has no gaps.</summary>
    public IEnumerable<MapTile> GoTo(MapTile end)
    {
        int across = Math.Abs(end.Column - Column);
        int up = Math.Abs(end.Row - Row);
        MapTile tile = this;
        yield return tile;

        for ((int wentAcross, int wentUp) = (0, 0); wentAcross + wentUp < across + up;)
        {
            if (((2 * wentAcross) + 1) * up < ((2 * wentUp) + 1) * across)
            {
                wentAcross++;
                tile = tile with { Column = tile.Column + Math.Sign(end.Column - Column) };
            }
            else
            {
                wentUp++;
                tile = tile with { Row = tile.Row + Math.Sign(end.Row - Row) };
            }

            yield return tile;
        }
    }
}
