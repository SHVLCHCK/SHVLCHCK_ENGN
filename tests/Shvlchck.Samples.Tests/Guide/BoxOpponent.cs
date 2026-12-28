// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A computer player for the <see cref="BoxGame"/>, who does not know the keys of the other side and guesses them.</summary>
internal sealed class BoxOpponent(BoxGame game, TurnPlannerSettings settings, int guessCount, RandomNumbers random)
{
    private readonly TurnPlanner<BoxSituation, int> planner = new(game);

    /// <summary>Chooses the first box. It gets only what its side knows, and never the real situation.</summary>
    public int ChooseBox(bool[] ownKeys, int otherKeyCount)
    {
        List<BoxSituation> guesses = [];

        for (int count = 0; count < guessCount; count++)
        {
            guesses.Add(game.Guess(ownKeys, otherKeyCount, random));
        }

        planner.BeginWithGuesses(guesses, settings, random);
        planner.Step(int.MaxValue);
        return planner.ChosenPlan.Moves[0];
    }
}
