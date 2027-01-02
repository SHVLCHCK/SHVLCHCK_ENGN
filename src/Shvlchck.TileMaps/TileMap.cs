// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.TileMaps;

/// <summary>The ground of a level as a grid of tiles. A tile is one unit wide and high, and row 0 is the lowest one.</summary>
/// <remarks>
/// The lower left corner of the map is at 0, 0 in the world, and Y points up. Beside the map everything is solid, so nothing
/// leaves it to the left or the right. Above and below it everything is empty, unless <see cref="IsSolidAboveAndBelow"/> is set.
/// <br/>
/// It only knows the ground, and draws nothing. <see cref="TileBox"/> moves things through it.
/// </remarks>
public sealed class TileMap
{
    /// <summary>The first number is the column and the second one the row.</summary>
    private readonly TileShape[,] shapes;

    /// <summary>Creates a map in code. Use <see cref="Load"/> for one from a data file.</summary>
    /// <param name="shapes">
    /// The tiles. The first number is the column from the left, and the second one the row from the bottom. The map takes a copy.
    /// </param>
    /// <param name="marks">The tiles that have a name, or null for none.</param>
    /// <exception cref="ArgumentException">Thrown when there are no tiles, or a mark is outside the map.</exception>
    public TileMap(TileShape[,] shapes, IReadOnlyList<TileMark>? marks = null)
    {
        ArgumentNullException.ThrowIfNull(shapes);

        if (shapes.Length == 0)
        {
            throw new ArgumentException("A map needs at least one column and one row of tiles.", nameof(shapes));
        }

        this.shapes = (TileShape[,])shapes.Clone();
        Marks = marks ?? [];

        if (Marks.FirstOrDefault(mark => !Contains(mark.Column, mark.Row)) is TileMark outside)
        {
            throw new ArgumentException(
                $"The mark '{outside.Name}' is at column {outside.Column} and row {outside.Row}, but {DescribeSize()}", nameof(marks));
        }
    }

    /// <summary>Gets how many tiles the map is wide.</summary>
    public int Columns => shapes.GetLength(0);

    /// <summary>Gets how many tiles the map is high.</summary>
    public int Rows => shapes.GetLength(1);

    /// <summary>Gets how many tiles the map is wide and high, such as for a camera.</summary>
    public Vector2 Size => new(Columns, Rows);

    /// <summary>
    /// Gets the tiles that have a name, such as the place where a character starts. A map that was read from a file has them in reading
    /// order, and a map made in code in the order in which they were given.
    /// </summary>
    public IReadOnlyList<TileMark> Marks { get; }

    /// <summary>Finds every tile that has a name, in the order of <see cref="Marks"/>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The marks, or nothing when no tile has the name.</returns>
    public IEnumerable<TileMark> FindMarks(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Marks.Where(mark => mark.Name == name);
    }

    /// <summary>Gives the first tile with a name, which the map must have, such as the one where the player begins.</summary>
    /// <param name="name">The name.</param>
    /// <param name="fileName">The file with the map, for the message when the tile is missing.</param>
    /// <returns>The tile.</returns>
    /// <exception cref="ShvlchckException">Thrown when no tile has the name.</exception>
    public TileMark FindTile(string name, string fileName)
    {
        return FindMarks(name).FirstOrDefault() ?? throw DataMistake.In(fileName, $"The map has no tile with the mark '{name}'.");
    }

    /// <summary>Says which name the tile at a place has, such as to find out what the player stands on.</summary>
    /// <param name="place">The place, in tiles from the lower left corner of the map. It can be outside the map.</param>
    /// <returns>The name, or null when the tile has none.</returns>
    public string? FindMark(Vector2 place)
    {
        (int column, int row) = ((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
        return Marks.FirstOrDefault(mark => mark.Column == column && mark.Row == row)?.Name;
    }

    /// <summary>
    /// Gets or sets whether the map is also closed at the top and the bottom. A game that is seen from above needs this. In one that
    /// is seen from the side, things can then neither jump out of the map nor fall into a pit.
    /// </summary>
    public bool IsSolidAboveAndBelow { get; set; }

    /// <summary>Makes the map that a data file has, and checks everything that a schema cannot.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the map, such as <c>levels/meadow.json</c>.</param>
    /// <param name="entry">The map in the contents of the file, which <c>data.Read</c> returned.</param>
    /// <param name="path">
    /// The name that <paramref name="entry"/> has in the file. When it is in a group, the names that lead to it have dots between
    /// them, such as <c>cave.map</c>.
    /// </param>
    /// <returns>The map.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the map has mistakes. The message lists them with their lines and columns. A very long list is cut short.
    /// </exception>
    public static TileMap Load(GameData data, string fileName, TileMapEntry entry, string path = "map")
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(entry);
        TileMap? map = TileMapReader.Read(entry, data.ReadBytes(fileName), path, out IReadOnlyList<TileMapMistake> mistakes);

        return map ?? throw new ShvlchckException(
            TileMapErrorCodes.WrongMap,
            string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {mistake.Place}: {mistake.Message}")));
    }

    /// <summary>Makes the map of a game that is seen from above. It is solid on all four sides, so nobody leaves it.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the map, such as <c>levels/meadow.json</c>.</param>
    /// <param name="entry">The map in the contents of the file, which <c>data.Read</c> returned.</param>
    /// <param name="path">The name that <paramref name="entry"/> has in the file, as in <see cref="Load"/>.</param>
    /// <returns>The map.</returns>
    /// <exception cref="ShvlchckException">Thrown when the map has mistakes, as in <see cref="Load"/>.</exception>
    public static TileMap LoadFromAbove(GameData data, string fileName, TileMapEntry entry, string path = "map")
    {
        TileMap map = Load(data, fileName, entry, path);
        map.IsSolidAboveAndBelow = true;
        return map;
    }

    /// <summary>Makes a map that can change without changing this one, such as for playing a level from its beginning again.</summary>
    /// <returns>The copy.</returns>
    public TileMap Copy()
    {
        return new TileMap(shapes, Marks) { IsSolidAboveAndBelow = IsSolidAboveAndBelow };
    }

    /// <summary>Makes the same map with left and right exchanged, so that one drawing gives two levels. The marks go along.</summary>
    /// <returns>The mirrored map.</returns>
    public TileMap Mirror()
    {
        TileShape[,] mirrored = new TileShape[Columns, Rows];

        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                mirrored[Columns - 1 - column, row] = Mirror(shapes[column, row]);
            }
        }

        return new TileMap(mirrored, [.. Marks.Select(mark => mark with { Column = Columns - 1 - mark.Column })]) { IsSolidAboveAndBelow = IsSolidAboveAndBelow };
    }

    /// <summary>Finds where a place of this map is in the mirrored one.</summary>
    /// <param name="place">The place, in tiles.</param>
    /// <returns>The place in the map from <see cref="Mirror()"/>.</returns>
    public Vector2 MirrorPlace(Vector2 place)
    {
        return place with { X = Columns - place.X };
    }

    /// <summary>Says what the ground of a tile is. The place can be outside the map.</summary>
    /// <param name="column">The column, counted from 0 at the left.</param>
    /// <param name="row">The row, counted from 0 at the bottom.</param>
    /// <returns>The shape.</returns>
    public TileShape GetShape(int column, int row)
    {
        if (column < 0 || column >= Columns)
        {
            return TileShape.Solid;
        }

        return row >= 0 && row < Rows ? shapes[column, row]
            : IsSolidAboveAndBelow ? TileShape.Solid
            : TileShape.Empty;
    }

    /// <summary>Changes a tile while the game runs, such as for digging or for a door. Every box notices it in its next move.</summary>
    /// <remarks>
    /// A box that is where the new ground is cannot move until there is room again. When that can happen, look at
    /// <see cref="TileBox.IsFree"/> afterward, and put the old shape back when it is false.
    /// </remarks>
    /// <param name="column">The column, counted from 0 at the left.</param>
    /// <param name="row">The row, counted from 0 at the bottom.</param>
    /// <param name="shape">What the ground of the tile is from now on. <see cref="TileShape.Empty"/> takes it away.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the tile is outside the map.</exception>
    public void SetShape(int column, int row, TileShape shape)
    {
        if (!Contains(column, row))
        {
            throw new ArgumentOutOfRangeException(
                column < 0 || column >= Columns ? nameof(column) : nameof(row),
                $"There is no tile at column {column} and row {row}, because {DescribeSize()}");
        }

        shapes[column, row] = shape;
    }

    /// <summary>Checks that a map is small enough for the rules of a game, such as for rules that keep a bit for each tile in one number.</summary>
    /// <param name="mostTiles">How many tiles the map may have.</param>
    /// <param name="fileName">The file with the map, for the message.</param>
    /// <exception cref="ShvlchckException">Thrown when the map has more tiles.</exception>
    public void ThrowIfLargerThan(int mostTiles, string fileName)
    {
        if (shapes.Length > mostTiles)
        {
            throw DataMistake.In(fileName, $"The map has {shapes.Length} tiles, but at most {mostTiles} are possible.");
        }
    }

    /// <summary>Says whether a tile is in the map.</summary>
    /// <param name="column">The column, counted from 0 at the left.</param>
    /// <param name="row">The row, counted from 0 at the bottom.</param>
    /// <returns>Whether it is.</returns>
    public bool Contains(int column, int row)
    {
        return column >= 0 && column < Columns && row >= 0 && row < Rows;
    }

    /// <summary>
    /// Says whether no solid tile is on the straight line between two places, such as for seeing somebody or for hitting them. Slopes and
    /// ledges are not in the way. Between two solid tiles that touch only with their corners, nothing gets through.
    /// </summary>
    /// <param name="from">The one place, in tiles from the lower left corner of the map.</param>
    /// <param name="to">The other place.</param>
    /// <returns>Whether the line is free.</returns>
    public bool IsLineFree(Vector2 from, Vector2 to)
    {
        NumberCheck.ThrowIfNotFinite(from, nameof(from));
        NumberCheck.ThrowIfNotFinite(to, nameof(to));
        Vector2 way = to - from;
        int column = (int)MathF.Floor(from.X);
        int row = (int)MathF.Floor(from.Y);
        int lastColumn = (int)MathF.Floor(to.X);
        int lastRow = (int)MathF.Floor(to.Y);
        int columnStep = way.X > 0f ? 1 : -1;
        int rowStep = way.Y > 0f ? 1 : -1;

        while (GetShape(column, row) != TileShape.Solid)
        {
            if (column == lastColumn && row == lastRow)
            {
                return true;
            }

            // Which edge of the tile comes first on the way? A line that ends in this column or row never reaches that edge.
            float toColumnEdge = column == lastColumn ? float.PositiveInfinity : (column + (columnStep > 0 ? 1 : 0) - from.X) / way.X;
            float toRowEdge = row == lastRow ? float.PositiveInfinity : (row + (rowStep > 0 ? 1 : 0) - from.Y) / way.Y;

            if (toColumnEdge == toRowEdge
                && GetShape(column + columnStep, row) == TileShape.Solid
                && GetShape(column, row + rowStep) == TileShape.Solid)
            {
                return false;
            }

            column += toColumnEdge <= toRowEdge ? columnStep : 0;
            row += toRowEdge <= toColumnEdge ? rowStep : 0;
        }

        return false;
    }

    private string DescribeSize()
    {
        return $"the map has the columns 0 to {Columns - 1} and the rows 0 to {Rows - 1}.";
    }

    private static TileShape Mirror(TileShape shape)
    {
        return shape switch
        {
            TileShape.SteepUpRight => TileShape.SteepUpLeft,
            TileShape.SteepUpLeft => TileShape.SteepUpRight,
            TileShape.GentleUpRightLow => TileShape.GentleUpLeftLow,
            TileShape.GentleUpRightHigh => TileShape.GentleUpLeftHigh,
            TileShape.GentleUpLeftLow => TileShape.GentleUpRightLow,
            TileShape.GentleUpLeftHigh => TileShape.GentleUpRightHigh,
            _ => shape,
        };
    }
}
