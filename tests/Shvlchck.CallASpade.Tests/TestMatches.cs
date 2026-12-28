// 261227_code
// 261227_documentation
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;

namespace Shvlchck.CallASpade.Tests;

/// <summary>Begins games without going through the first menu.</summary>
internal static class TestMatches
{
    /// <summary>Begins a free game against the first guest with their cards, shuffled from the next number of the game.</summary>
    public static void BeginFreeGame(HeadlessGame<CallASpadeGame> game)
    {
        game.Game.BeginMatch(new MatchSetup(Opponent: 0, Cards: 0, Lender: null, IsEvening: false, IsLesson: false));
    }

    /// <summary>Skips everything that is said, one conversation after the other.</summary>
    public static void SkipTalk(this HeadlessGame<CallASpadeGame> game)
    {
        for (int count = 0; game.Game.Flow.Screen == GameScreen.Talking; count++)
        {
            Assert.True(count < 10, "The talking does not end.");
            game.Play("press back");
        }
    }
}
