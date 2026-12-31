// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// Which tiles somebody can get at with an action in a turn, with the way that they can go first. It works out each answer once and remembers
/// it.
/// </summary>
/// <remarks>
/// It takes for granted that nobody stands in the way, so it rather says yes too often than too rarely. The rules themselves say exactly what is
/// possible, but they would take a hundred times as long.
/// </remarks>
internal sealed class ReachTable(BattleMap map)
{
    private const int BitsPerPart = 64;

    private readonly Dictionary<(BattleAction Action, int Size, GridPlace Place, int Steps), ulong[]> tilesInTurn = new(new KeyComparer());
    private readonly Dictionary<(BattleAction Action, int Size, GridPlace Place, int Steps), ulong[]> tilesFromPlace = new(new KeyComparer());
    private readonly GridWays ways = new(map.Columns, map.Rows);

    /// <summary>Finds the tiles that somebody can get at.</summary>
    /// <param name="action">With what.</param>
    /// <param name="area">Where they stand.</param>
    /// <param name="steps">How many steps they can go first.</param>
    /// <returns>One bit for each tile, for <see cref="Contains"/>.</returns>
    public ulong[] Find(BattleAction action, GridArea area, int steps)
    {
        if (!tilesInTurn.TryGetValue((action, area.Size, area.Place, steps), out ulong[]? tiles))
        {
            tiles = new ulong[(map.TileCount + BitsPerPart - 1) / BitsPerPart];
            ways.Find(new EmptyGround(map), area, steps);

            foreach (GridPlace place in ways.Reached)
            {
                ulong[] fromPlace = FindFromPlace(action, area with { Place = place });

                for (int part = 0; part < tiles.Length; part++)
                {
                    tiles[part] |= fromPlace[part];
                }
            }

            tilesInTurn.Add((action, area.Size, area.Place, steps), tiles);
        }

        return tiles;
    }

    /// <summary>Says whether one of the tiles of an area is among those that were found.</summary>
    public bool Contains(ulong[] tiles, GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            if (IsMarked(area.GetTile(index), tiles))
            {
                return true;
            }
        }

        return false;
    }

    private ulong[] FindFromPlace(BattleAction action, GridArea area)
    {
        if (tilesFromPlace.TryGetValue((action, area.Size, area.Place, 0), out ulong[]? tiles))
        {
            return tiles;
        }

        tiles = new ulong[(map.TileCount + BitsPerPart - 1) / BitsPerPart];
        tilesFromPlace.Add((action, area.Size, area.Place, 0), tiles);

        if (action.Way == ActionWay.Throw)
        {
            MarkThrows(area, action.ReachOrOne, tiles);
        }
        else
        {
            MarkStraightWays(area, action.ReachOrOne, tiles);
        }

        return tiles;
    }

    private void MarkThrows(GridArea area, int reach, ulong[] tiles)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            GridPlace from = area.GetTile(index);

            for (int rows = -reach; rows <= reach; rows++)
            {
                int mostColumns = reach - Math.Abs(rows);

                for (int columns = -mostColumns; columns <= mostColumns; columns++)
                {
                    GridPlace to = new(from.Column + columns, from.Row + rows);

                    if (map.Contains(to) && !IsMarked(to, tiles) && GridLine.IsClear(new ThrowCover(map), from, to))
                    {
                        Mark(to, tiles);
                    }
                }
            }
        }
    }

    /// <summary>Marks what a charge runs over. Something that only works on the next tile is a charge of one tile.</summary>
    private void MarkStraightWays(GridArea area, int reach, ulong[] tiles)
    {
        for (int direction = 0; direction < 4; direction++)
        {
            GridArea runner = area;

            for (int step = 0; step < reach; step++)
            {
                for (int index = 0; index < runner.Size; index++)
                {
                    Mark(runner.GetBeside((GridDirection)direction, index), tiles);
                }

                runner = runner.Next((GridDirection)direction);

                if (!map.HasRoom(runner))
                {
                    break;
                }
            }
        }
    }

    private bool IsMarked(GridPlace place, ulong[] tiles)
    {
        int tile = map.GetIndex(place);
        return (tiles[tile / BitsPerPart] & (1UL << (tile % BitsPerPart))) != 0;
    }

    private void Mark(GridPlace place, ulong[] tiles)
    {
        if (map.Contains(place))
        {
            int tile = map.GetIndex(place);
            tiles[tile / BitsPerPart] |= 1UL << (tile % BitsPerPart);
        }
    }

    /// <summary>Compares actions only by whether they are the same object. Comparing everything in them would take much longer.</summary>
    private sealed class KeyComparer : IEqualityComparer<(BattleAction Action, int Size, GridPlace Place, int Steps)>
    {
        public bool Equals(
            (BattleAction Action, int Size, GridPlace Place, int Steps) first, (BattleAction Action, int Size, GridPlace Place, int Steps) second)
        {
            return ReferenceEquals(first.Action, second.Action)
                && first.Size == second.Size
                && first.Place == second.Place
                && first.Steps == second.Steps;
        }

        public int GetHashCode((BattleAction Action, int Size, GridPlace Place, int Steps) key)
        {
            int action = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Action);
            return HashCode.Combine(action, key.Size, key.Place.Column, key.Place.Row, key.Steps);
        }
    }
}
