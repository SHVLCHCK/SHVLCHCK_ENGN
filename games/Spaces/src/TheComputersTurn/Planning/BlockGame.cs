// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.TileMaps;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Games.Spaces.TheComputersTurn.Planning;

/// <summary>One part of a turn.</summary>
internal enum BlockMove
{
    Left,
    Right,
    Up,
    Down,
    EndTurn,
}

/// <summary>One situation of the game. The engine makes many of them while it thinks.</summary>
internal sealed class BlockSituation
{
    /// <summary>The numbers of the tiles where the two sides are. 0 is the player, and 1 the computer.</summary>
    public int[] Places { get; } = new int[2];

    /// <summary>How many blocks each side has taken.</summary>
    public int[] Points { get; } = new int[2];

    /// <summary>A bit for each tile on which a block lies.</summary>
    public ulong Blocks { get; set; }

    public int Turn { get; set; }

    public int StepsLeft { get; set; }

    public int Side => Turn % 2;

    public bool IsOver => Blocks == 0;
}

/// <summary>
/// The rules: two sides take turns, go a few steps and take the blocks on their way. The engine asks only these rules when it plans, so another
/// game needs only another class like this one.
/// </summary>
internal sealed class BlockGame(TileMap map, int stepsPerTurn) : ITurnGame<BlockSituation, BlockMove>
{
    /// <summary>How much a block counts beside the way to the next one.</summary>
    private const int ScoreOfBlock = 100;

    /// <summary>Where each move leads, in the order of <see cref="BlockMove"/>.</summary>
    private static readonly (int Right, int Up)[] Ways = [(-1, 0), (1, 0), (0, 1), (0, -1), (0, 0)];

    /// <summary>The tiles have numbers, from left to right and from the lowest row up.</summary>
    public int GetNumber(int column, int row)
    {
        return (row * map.Columns) + column;
    }

    public (int Column, int Row) GetTile(int number)
    {
        return (number % map.Columns, number / map.Columns);
    }

    /// <summary>Gives the tile to which a move leads, or null when a wall or the other side is there. To end the turn is always possible.</summary>
    public int? FindGoal(BlockSituation situation, BlockMove move)
    {
        (int column, int row) = GetTile(situation.Places[situation.Side]);
        (column, row) = (column + Ways[(int)move].Right, row + Ways[(int)move].Up);
        bool isWall = !map.Contains(column, row) || map.GetShape(column, row) != TileShape.Empty;
        return isWall || situation.Places[1 - situation.Side] == GetNumber(column, row) ? null : GetNumber(column, row);
    }

    public BlockSituation CreateSituation()
    {
        return new BlockSituation { StepsLeft = stepsPerTurn };
    }

    public void Copy(BlockSituation from, BlockSituation to)
    {
        from.Places.CopyTo(to.Places, 0);
        from.Points.CopyTo(to.Points, 0);
        (to.Blocks, to.Turn, to.StepsLeft) = (from.Blocks, from.Turn, from.StepsLeft);
    }

    public int GetTurn(BlockSituation situation)
    {
        return situation.Turn;
    }

    public int GetSide(BlockSituation situation)
    {
        return situation.Side;
    }

    public void ListMoves(BlockSituation situation, bool isAnswer, List<BlockMove> moves)
    {
        for (BlockMove move = BlockMove.Left; move <= BlockMove.EndTurn && !situation.IsOver; move++)
        {
            if (FindGoal(situation, move) is not null)
            {
                moves.Add(move);
            }
        }
    }

    public bool TryMove(BlockSituation situation, BlockMove move)
    {
        if (FindGoal(situation, move) is not int goal)
        {
            return false;
        }

        situation.Places[situation.Side] = goal;
        situation.Points[situation.Side] += (int)((situation.Blocks >> goal) & 1);
        situation.Blocks &= ~(1UL << goal);
        situation.StepsLeft = move == BlockMove.EndTurn ? 0 : situation.StepsLeft - 1;

        if (situation.StepsLeft == 0)
        {
            situation.Turn++;
            situation.StepsLeft = stepsPerTurn;
        }

        return true;
    }

    /// <summary>More blocks than the other side are good, and so is a short way to the next one.</summary>
    public int Judge(BlockSituation situation, int side)
    {
        int points = situation.Points[side] - situation.Points[1 - side];
        return (points * ScoreOfBlock) + FindDistance(situation, 1 - side) - FindDistance(situation, side);
    }

    /// <summary>All numbers are mixed into the key, so that two situations almost never have the same one.</summary>
    public ulong GetKey(BlockSituation situation)
    {
        ulong sides = (uint)((situation.Places[0] << 24) | (situation.Places[1] << 16) | (situation.Points[0] << 8) | situation.Points[1]);
        ulong time = (ulong)(uint)((situation.Turn << 8) | situation.StepsLeft) << 32;
        return (situation.Blocks * 0x9E3779B97F4A7C15UL) ^ BitOperations.RotateLeft((sides | time) * 0xC2B2AE3D27D4EB4FUL, 31);
    }

    /// <summary>How many steps it is to the next block when nothing is in the way.</summary>
    private int FindDistance(BlockSituation situation, int side)
    {
        (int column, int row) = GetTile(situation.Places[side]);
        int nearest = situation.IsOver ? 0 : int.MaxValue;

        for (ulong left = situation.Blocks; left != 0; left &= left - 1)
        {
            (int blockColumn, int blockRow) = GetTile(BitOperations.TrailingZeroCount(left));
            nearest = Math.Min(nearest, Math.Abs(blockColumn - column) + Math.Abs(blockRow - row));
        }

        return nearest;
    }
}
