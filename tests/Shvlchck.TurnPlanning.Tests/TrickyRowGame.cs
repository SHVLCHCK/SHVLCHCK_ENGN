// 261227_code
// 261227_documentation
using Shvlchck.Samples.Tests.Guide;

namespace Shvlchck.TurnPlanning.Tests;

/// <summary>The game of the guide with moves that turn out to be impossible. It also counts what the planner tries.</summary>
internal sealed class TrickyRowGame(int[] coins, int coinsInTurn = 1) : ITurnGame<RowSituation, RowEnd>
{
    /// <summary>This can never be done, although it is in the list.</summary>
    public const RowEnd Middle = (RowEnd)2;

    private readonly RowGame game = new(coins, coinsInTurn);

    /// <summary>True when all the moves turn out to be impossible.</summary>
    public bool IsStuck { get; init; }

    /// <summary>How many moves were tried in all.</summary>
    public int Tried { get; private set; }

    public RowSituation Begin()
    {
        return game.Begin();
    }

    public RowSituation CreateSituation()
    {
        return game.CreateSituation();
    }

    public void Copy(RowSituation from, RowSituation to)
    {
        game.Copy(from, to);
    }

    public int GetTurn(RowSituation situation)
    {
        return game.GetTurn(situation);
    }

    public int GetSide(RowSituation situation)
    {
        return game.GetSide(situation);
    }

    public void ListMoves(RowSituation situation, bool isAnswer, List<RowEnd> moves)
    {
        game.ListMoves(situation, isAnswer, moves);

        if (moves.Count > 0)
        {
            moves.Insert(0, Middle);
        }
    }

    public bool TryMove(RowSituation situation, RowEnd move)
    {
        Tried++;
        return move != Middle && !IsStuck && game.TryMove(situation, move);
    }

    public int Judge(RowSituation situation, int side)
    {
        return game.Judge(situation, side);
    }

    public ulong GetKey(RowSituation situation)
    {
        return game.GetKey(situation);
    }
}
