// 261227_code
// 261227_documentation
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A situation of the <see cref="RowGame"/>.</summary>
internal sealed class RowSituation
{
    /// <summary>The first coin that is left.</summary>
    public int First { get; set; }

    /// <summary>The last coin that is left. It is before the first one when none is left.</summary>
    public int Last { get; set; }

    public int Turn { get; set; }

    public int TakenInTurn { get; set; }

    public int[] Points { get; } = new int[2];
}

/// <summary>From which end of the row somebody takes a coin.</summary>
internal enum RowEnd
{
    Left,
    Right,
}

/// <summary>Two people take coins from either end of a row, and whoever has more in the end wins.</summary>
/// <param name="coins">What the coins of the row are worth.</param>
/// <param name="coinsInTurn">How many coins somebody takes in a turn.</param>
internal sealed class RowGame(int[] coins, int coinsInTurn = 1) : ITurnGame<RowSituation, RowEnd>
{
    public RowSituation Begin()
    {
        return new RowSituation { Last = coins.Length - 1 };
    }

    public RowSituation CreateSituation()
    {
        return new RowSituation();
    }

    public void Copy(RowSituation from, RowSituation to)
    {
        (to.First, to.Last, to.Turn, to.TakenInTurn) = (from.First, from.Last, from.Turn, from.TakenInTurn);
        from.Points.CopyTo(to.Points, 0);
    }

    public int GetTurn(RowSituation situation)
    {
        return situation.Turn;
    }

    public int GetSide(RowSituation situation)
    {
        return situation.Turn % 2;
    }

    // It stays empty when no coin is left, so the planner knows that the game is over.
    public void ListMoves(RowSituation situation, bool isAnswer, List<RowEnd> moves)
    {
        if (situation.First <= situation.Last)
        {
            moves.Add(RowEnd.Left);
            moves.Add(RowEnd.Right);
        }
    }

    public bool TryMove(RowSituation situation, RowEnd move)
    {
        int coin = move == RowEnd.Left ? coins[situation.First++] : coins[situation.Last--];
        situation.Points[GetSide(situation)] += coin;
        situation.TakenInTurn++;

        if (situation.TakenInTurn == coinsInTurn || situation.First > situation.Last)
        {
            situation.TakenInTurn = 0;
            situation.Turn++;
        }

        return true;
    }

    public int Judge(RowSituation situation, int side)
    {
        return situation.Points[side] - situation.Points[1 - side];
    }

    public ulong GetKey(RowSituation situation)
    {
        ulong key = 0;

        foreach (int part in (ReadOnlySpan<int>)
            [situation.First, situation.Last + 1, situation.Turn, situation.TakenInTurn, situation.Points[0], situation.Points[1]])
        {
            key = (key * 1009) + (ulong)part;
        }

        return key;
    }
}
