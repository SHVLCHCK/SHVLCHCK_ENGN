// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The guide's example for guessing what is hidden does what the guide says.</summary>
public sealed class BoxGameTests
{
    private static readonly TurnPlannerSettings Settings = new()
    {
        PlansKept = 10,
        PlansAnswered = 10,
        AnswersKept = 1,
        MostSituations = 10_000,
        AlmostEqual = 0,
    };

    [Fact]
    public void TheOpponentTakesTheBoxThatItWouldLoseMostOften()
    {
        // It has keys for the first two boxes. The other one has two keys for any of the three, and nobody but the other one could ever
        // open the last box, so only the first two matter. They are lost equally often, so the one with more coins comes first.
        BoxGame game = new([4, 6, 9]);

        for (int seed = 0; seed < 20; seed++)
        {
            BoxOpponent opponent = new(game, Settings, guessCount: 200, new RandomNumbers(seed));

            Assert.Equal(1, opponent.ChooseBox([true, true, false], otherKeyCount: 2));
        }
    }
}
