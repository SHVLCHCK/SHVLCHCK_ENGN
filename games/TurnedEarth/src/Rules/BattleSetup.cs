// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>Everything about a battle that stays the same while it goes on. All copies of a battle share one.</summary>
/// <param name="Map">The ground.</param>
/// <param name="Pieces">Everybody who takes part. In a battle, somebody is the number of their place in this list.</param>
/// <param name="HeartsForPushAgainst">How many more hearts somebody loses who is pushed against something.</param>
internal sealed record BattleSetup(BattleMap Map, IReadOnlyList<BattlePiece> Pieces, int HeartsForPushAgainst)
{
    /// <summary>Lists what makes a battle impossible, in words for whoever wrote its file.</summary>
    /// <returns>The mistakes. The list is empty when there are none.</returns>
    public IReadOnlyList<string> FindMistakes()
    {
        List<string> mistakes = [];

        foreach (Side side in Enum.GetValues<Side>())
        {
            if (!Pieces.Any(piece => piece.Side == side))
            {
                mistakes.Add($"The {side.ToString().ToLowerInvariant()} have nobody on the map. Put at least one of them on it.");
            }
        }

        foreach ((int index, BattlePiece piece) in Pieces.Index())
        {
            if (FindClosedTile(piece.StartArea) is GridPlace closed)
            {
                mistakes.Add($"{piece.Name} needs {DescribeSize(piece)}, but nobody can stand on {DescribeTile(closed)}.");
            }

            foreach (BattlePiece other in Pieces.Take(index).Where(other => SharesTile(piece.StartArea, other.StartArea)))
            {
                mistakes.Add($"{piece.Name} and {other.Name} share a tile. Move one of them.");
            }
        }

        return mistakes;
    }

    /// <summary>
    /// Says whether a battle can go on when this takes the place of what it began with: the same people on a map that is open and
    /// closed in the same places. Only their numbers may differ.
    /// </summary>
    public bool CanTakeOver(BattleSetup old)
    {
        return Map.Columns == old.Map.Columns
            && Map.Rows == old.Map.Rows
            && AllTiles().All(tile => Map.IsClosed(tile) == old.Map.IsClosed(tile))
            && Pieces.Select(DescribeStart).SequenceEqual(old.Pieces.Select(DescribeStart));
    }

    private static (string Kind, int Size, Side Side, GridPlace Start) DescribeStart(BattlePiece piece)
    {
        return (piece.Kind.Key, piece.Kind.Size, piece.Side, piece.Start);
    }

    private static bool SharesTile(GridArea first, GridArea second)
    {
        return Enumerable.Range(0, first.TileCount).Any(index => second.Contains(first.GetTile(index)));
    }

    private static string DescribeSize(BattlePiece piece)
    {
        return piece.Kind.Size == 1 ? "a tile" : $"{piece.Kind.Size} by {piece.Kind.Size} tiles";
    }

    private string DescribeTile(GridPlace tile)
    {
        // Whoever writes a map counts its lines from the top.
        return Map.Contains(tile)
            ? $"line {Map.Rows - tile.Row}, character {tile.Column + 1} of 'rows'"
            : "a tile outside the map";
    }

    private GridPlace? FindClosedTile(GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            if (Map.IsClosed(area.GetTile(index)))
            {
                return area.GetTile(index);
            }
        }

        return null;
    }

    private IEnumerable<GridPlace> AllTiles()
    {
        return from row in Enumerable.Range(0, Map.Rows)
               from column in Enumerable.Range(0, Map.Columns)
               select new GridPlace(column, row);
    }
}
