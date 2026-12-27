// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>The straight line from the middle of a tile to the middle of another one, such as the way of something thrown.</summary>
/// <remarks>It is stricter than <see cref="GridSight"/>, which needs only one free line among all between two tiles.</remarks>
internal static class GridLine
{
    /// <summary>
    /// Says whether nothing between two tiles hides one from the other. The two themselves do not count. Where the line touches only
    /// the corner between tiles, it is free as long as one of the two beside the corner is.
    /// </summary>
    public static bool IsClear<TView>(TView view, GridPlace from, GridPlace to)
        where TView : IGridView
    {
        int columns = Math.Abs(to.Column - from.Column);
        int rows = Math.Abs(to.Row - from.Row);
        GridPlace right = new(Math.Sign(to.Column - from.Column), 0);
        GridPlace up = new(0, Math.Sign(to.Row - from.Row));
        GridPlace tile = from;

        // Above 0 the line leaves the tile at its side, below 0 at its top or bottom, and at 0 exactly at a corner.
        int balance = columns - rows;

        while (tile != to)
        {
            if (balance == 0 && Hides(view, Add(tile, right), to) && Hides(view, Add(tile, up), to))
            {
                return false;
            }

            int change = 0;
            GridPlace next = tile;

            if (balance >= 0)
            {
                next = Add(next, right);
                change -= 2 * rows;
            }

            if (balance <= 0)
            {
                next = Add(next, up);
                change += 2 * columns;
            }

            balance += change;
            tile = next;

            if (Hides(view, tile, to))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Hides<TView>(TView view, GridPlace tile, GridPlace to)
        where TView : IGridView
    {
        return tile != to && view.Hides(tile);
    }

    private static GridPlace Add(GridPlace tile, GridPlace step)
    {
        return new GridPlace(tile.Column + step.Column, tile.Row + step.Row);
    }
}
