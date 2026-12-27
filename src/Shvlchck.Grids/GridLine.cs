// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>The straight line from the middle of a tile to the middle of another one, such as the way of something thrown.</summary>
/// <remarks>It is stricter than <see cref="GridSight"/>, which needs only one free line among all between two tiles.</remarks>
public static class GridLine
{
    /// <summary>
    /// Says whether nothing between two tiles hides one from the other. The two themselves do not count. Where the line touches only
    /// the corner between tiles, it is free as long as one of the two beside the corner is.
    /// </summary>
    /// <typeparam name="TCover">The struct of the game that knows what hides something.</typeparam>
    /// <param name="cover">What hides something. It is asked only about tiles between the two.</param>
    /// <param name="from">One tile, which must be in the map.</param>
    /// <param name="to">The other one, which must be in the map too.</param>
    /// <returns>True when the line is free. It is the same in both directions.</returns>
    public static bool IsClear<TCover>(TCover cover, GridPlace from, GridPlace to)
        where TCover : IGridCover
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
            if (balance == 0 && Hides(cover, Add(tile, right), to) && Hides(cover, Add(tile, up), to))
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

            if (Hides(cover, tile, to))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Hides<TCover>(TCover cover, GridPlace tile, GridPlace to)
        where TCover : IGridCover
    {
        return tile != to && cover.Hides(tile);
    }

    private static GridPlace Add(GridPlace tile, GridPlace step)
    {
        return new GridPlace(tile.Column + step.Column, tile.Row + step.Row);
    }
}
