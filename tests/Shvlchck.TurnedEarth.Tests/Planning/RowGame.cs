// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Planning;

namespace Shvlchck.TurnedEarth.Tests.Planning;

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

/// <summary>
/// A small game that has nothing to do with Turned Earth: two people take coins from either end of a row, and whoever has more in the
/// end wins. It shows that the planner can play other games too.
/// </summary>
/// <param name="coins">What the coins of the row are worth.</param>
/// <param name="coinsInTurn">How many coins somebody takes in a turn.</param>
internal sealed class RowGame(int[] coins, int coinsInTurn = 1) : ITurnGame<RowSituation, RowGame.End>
{
    /// <summary>From which end somebody takes a coin.</summary>
    internal enum End
    {
        Left,
        Right,

        /// <summary>This can never be done, although it is in the list.</summary>
        Middle,
    }

    /// <summary>True when the list has moves that turn out to be impossible.</summary>
    public bool HasImpossibleMoves { get; init; }

    /// <summary>True when all the moves turn out to be impossible.</summary>
    public bool IsStuck { get; init; }

    /// <summary>How many moves were tried in all.</summary>
    public int Tried { get; private set; }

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

    public void ListMoves(RowSituation situation, bool isAnswer, List<End> moves)
    {
        if (situation.First > situation.Last)
        {
            return;
        }

        if (HasImpossibleMoves)
        {
            moves.Add(End.Middle);
        }

        moves.Add(End.Left);
        moves.Add(End.Right);
    }

    public bool TryMove(RowSituation situation, End move)
    {
        Tried++;

        if (move == End.Middle || IsStuck)
        {
            return false;
        }

        int coin = move == End.Left ? coins[situation.First++] : coins[situation.Last--];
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
