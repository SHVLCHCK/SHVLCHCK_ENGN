// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>Asks an opponent what it would do in a match of a test.</summary>
internal static class OpponentTest
{
    public static MatchChoice Ask(TestMatch game, CardOpponentFile? numbers = null)
    {
        return new CardOpponent(game.Match.Catalog, numbers).Choose(game.Match.CreateView(game.Match.Chooser));
    }

    /// <summary>Asks in a turn in which a shard was put down already.</summary>
    public static MatchChoice AskAfterShard(TestMatch game, CardOpponentFile? numbers = null)
    {
        game.State.Sides[game.Match.Chooser].ShardsPut = 1;
        return Ask(game, numbers);
    }

    /// <summary>Asks until the match waits for the other side, or until the turn of this one is over.</summary>
    public static void PlayOneTurn(CardOpponent opponent, CardMatch match)
    {
        int turn = match.Turn;
        int side = match.Chooser;

        while (!match.IsOver && match.Turn == turn && match.Chooser == side)
        {
            match.Do(opponent.Choose(match.CreateView(side)));
        }
    }
}
