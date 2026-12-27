// 261226_code
// 261226_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.Games.DeepSett.Drawing;

/// <summary>Knows which ground lies where in an area, and where it ends.</summary>
internal sealed class GroundLayout
{
    private readonly Area area;
    private readonly string?[,] grounds;

    /// <param name="area">The area.</param>
    /// <param name="marks">The marks that are grounds with an edge, such as a path.</param>
    public GroundLayout(Area area, IReadOnlyCollection<string> marks)
    {
        this.area = area;
        grounds = new string?[area.Map.Columns, area.Map.Rows];

        foreach (TileMark mark in area.Map.Marks)
        {
            // The area knows better than the map what a mark of its own stands for.
            string name = area.GetMark(mark.Column, mark.Row)!;
            grounds[mark.Column, mark.Row] = marks.Contains(name) ? name : FindGroundAround(mark, marks);
        }
    }

    /// <summary>Gives the ground of a tile, or null for the usual one and outside.</summary>
    public string? GetGround(int column, int row)
    {
        return area.Map.Contains(column, row) ? grounds[column, row] : null;
    }

    /// <summary>Finds the edges of a ground. It goes on below a wall, so it has none there.</summary>
    public QuarterCase FindCaseOfGround(string ground, int column, int row, TileQuarter quarter)
    {
        return TileQuarter.FindCase(
            GoesOn(ground, column + quarter.Side, row),
            GoesOn(ground, column, row + quarter.End),
            GoesOn(ground, column + quarter.Side, row + quarter.End));
    }

    /// <summary>Finds the edges of the upper side of a wall.</summary>
    public QuarterCase FindCaseOfWall(int column, int row, TileQuarter quarter)
    {
        return TileQuarter.FindCase(
            IsWall(column + quarter.Side, row),
            IsWall(column, row + quarter.End),
            IsWall(column + quarter.Side, row + quarter.End));
    }

    /// <summary>
    /// Says whether a wall shows. Outside of the area everything is wall, except behind an exit at its edge. A wall there would cover it.
    /// </summary>
    public bool IsWall(int column, int row)
    {
        return area.Map.Contains(column, row) ? area.IsWall(column, row) : !IsExitNextTo(column, row);
    }

    private bool IsExitNextTo(int column, int row)
    {
        (int nearestColumn, int nearestRow) = FindNearest(column, row);
        return area.GetMark(nearestColumn, nearestRow) is string mark && area.Exits.ContainsKey(mark);
    }

    private bool GoesOn(string ground, int column, int row)
    {
        (int nearestColumn, int nearestRow) = FindNearest(column, row);
        return IsWall(column, row) || grounds[nearestColumn, nearestRow] == ground;
    }

    /// <summary>Finds the tile of the area that is nearest to one that can be outside.</summary>
    private (int Column, int Row) FindNearest(int column, int row)
    {
        return (Math.Clamp(column, 0, area.Map.Columns - 1), Math.Clamp(row, 0, area.Map.Rows - 1));
    }

    /// <summary>
    /// A tile has only one mark, so a barrel on a path or a stone in the water does not say what is below it. The ground on two sides of
    /// it does. At the edge of the area, the ground on one side is enough, so that a path goes on through an exit. Soft ground is left out,
    /// because a place that looks soft must be soft.
    /// </summary>
    private string? FindGroundAround(TileMark mark, IReadOnlyCollection<string> marks)
    {
        return marks.FirstOrDefault(ground => ground != AreaMark.SoftGround
            && (IsOnBothSides(ground, right: 1, up: 0) || IsOnBothSides(ground, right: 0, up: 1)));

        bool IsOnBothSides(string ground, int right, int up)
        {
            bool isBefore = Is(ground, -right, -up);
            bool isBehind = Is(ground, right, up);
            return (isBefore && isBehind) || (isBefore && IsOutside(right, up)) || (isBehind && IsOutside(-right, -up));
        }

        bool Is(string ground, int right, int up)
        {
            return area.GetMark(mark.Column + right, mark.Row + up) == ground;
        }

        bool IsOutside(int right, int up)
        {
            return !area.Map.Contains(mark.Column + right, mark.Row + up);
        }
    }
}
