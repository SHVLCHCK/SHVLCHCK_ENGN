// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A situation of the <see cref="BoxGame"/>, with everything in it, also what is hidden from one of the sides.</summary>
/// <param name="boxCount">How many boxes there are.</param>
internal sealed class BoxSituation(int boxCount)
{
    public bool[] IsOpen { get; } = new bool[boxCount];

    /// <summary>For each side, which boxes it has a key for. The other side does not know it.</summary>
    public bool[][] Keys { get; } = [new bool[boxCount], new bool[boxCount]];

    public int[] Coins { get; } = new int[2];

    public int Turn { get; set; }
}

/// <summary>
/// Boxes with coins stand on the table. Both sides hold keys that the other one does not see. In a turn, somebody opens a box and takes
/// its coins. Whoever has no key that fits passes.
/// </summary>
/// <param name="coins">How many coins are in each box. Both sides see that.</param>
internal sealed class BoxGame(int[] coins) : ITurnGame<BoxSituation, int>
{
    /// <summary>The move of somebody who can open nothing.</summary>
    public const int Pass = -1;

    /// <summary>
    /// Makes up a situation that could be true for a side: the other one has as many keys as it can count, but for boxes that chance
    /// chooses.
    /// </summary>
    /// <param name="ownKeys">Which boxes the side itself has a key for.</param>
    /// <param name="otherKeyCount">How many keys the other side holds.</param>
    /// <param name="random">Chooses the keys of the other side.</param>
    public BoxSituation Guess(bool[] ownKeys, int otherKeyCount, RandomNumbers random)
    {
        BoxSituation guess = CreateSituation();
        ownKeys.CopyTo(guess.Keys[0], 0);
        int[] boxes = [.. Enumerable.Range(0, coins.Length)];
        random.Shuffle(boxes);

        foreach (int box in boxes.Take(otherKeyCount))
        {
            guess.Keys[1][box] = true;
        }

        return guess;
    }

    public BoxSituation CreateSituation()
    {
        return new BoxSituation(coins.Length);
    }

    public void Copy(BoxSituation from, BoxSituation to)
    {
        from.IsOpen.CopyTo(to.IsOpen, 0);
        from.Keys[0].CopyTo(to.Keys[0], 0);
        from.Keys[1].CopyTo(to.Keys[1], 0);
        from.Coins.CopyTo(to.Coins, 0);
        to.Turn = from.Turn;
    }

    public int GetTurn(BoxSituation situation)
    {
        return situation.Turn;
    }

    public int GetSide(BoxSituation situation)
    {
        return situation.Turn % 2;
    }

    public void ListMoves(BoxSituation situation, bool isAnswer, List<int> moves)
    {
        for (int box = 0; box < coins.Length; box++)
        {
            if (CanOpen(situation, box))
            {
                moves.Add(box);
            }
        }

        if (moves.Count == 0)
        {
            moves.Add(Pass);
        }
    }

    public bool TryMove(BoxSituation situation, int move)
    {
        if (move != Pass)
        {
            if (!CanOpen(situation, move))
            {
                return false;
            }

            situation.IsOpen[move] = true;
            situation.Coins[GetSide(situation)] += coins[move];
        }

        situation.Turn++;
        return true;
    }

    public int Judge(BoxSituation situation, int side)
    {
        return situation.Coins[side] - situation.Coins[1 - side];
    }

    public ulong GetKey(BoxSituation situation)
    {
        ulong key = (ulong)situation.Turn;

        for (int box = 0; box < coins.Length; box++)
        {
            key = (key * 2) + (situation.IsOpen[box] ? 1UL : 0UL);
        }

        return (((key * 1009) + (ulong)situation.Coins[0]) * 1009) + (ulong)situation.Coins[1];
    }

    private bool CanOpen(BoxSituation situation, int box)
    {
        return !situation.IsOpen[box] && situation.Keys[GetSide(situation)][box];
    }
}
