// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.TurnPlanning;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Opponent;

public sealed class DuelTurnGameTests
{
    private static readonly JudgeWeights Weights = new(Honey: 100, ReachPercent: 50, Won: 1000);

    [Fact]
    public void ACardThatIsThereTwiceIsListedOnce()
    {
        Duel duel = Start([Shovel(3), Shovel(3), Hammer, Hammer], [Hoe(1), Hoe(2), Hoe(3), Hoe(4)]);
        List<DuelCommand> moves = [];

        CreateGame(duel.Setup).ListMoves(duel, isAnswer: false, moves);

        Assert.Equal([new(0, 0), new(0, 1), new(0, 2), new(0, 3), new(2, Duel.EveryHole)], moves);
    }

    /// <summary>Two ways to the same table must be the same for the search, and two different tables must not.</summary>
    [Fact]
    public void TheKeyMeansTheSituationAndNotTheWayThere()
    {
        Duel start = Start([Shovel(1), Pick(2), Pick(2), Heap], [Hoe(1), Hoe(2), Hoe(3), Hoe(4)]);
        DuelTurnGame game = CreateGame(start.Setup);
        Duel first = Copy(start);
        Duel second = Copy(start);
        Assert.Equal(game.GetKey(first), game.GetKey(second));

        Play(first, card: 1, hole: 0);
        Play(second, card: 2, hole: 0);
        Assert.Equal(game.GetKey(first), game.GetKey(second));

        Duel other = Copy(start);
        Play(other, card: 1, hole: 1);
        Assert.NotEqual(game.GetKey(first), game.GetKey(other));
    }

    [Fact]
    public void DifferentSituationsHaveDifferentKeys()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        DuelTurnGame game = CreateGame(setup);
        HashSet<ulong> keys = [];
        int count = 0;

        for (int seed = 1; seed <= 200; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, Side.Near);
            RandomNumbers choices = new(seed);

            while (!duel.IsOver)
            {
                keys.Add(game.GetKey(duel));
                count++;
                DuelRules.Play(duel, choices.Pick(ListCommands(duel)));
            }
        }

        Assert.Equal(count, keys.Count);
    }

    [Fact]
    public void AMoveThatIsNotAllowedChangesNothing()
    {
        Duel duel = Start([Shovel(1), Pick(2), Pick(2), Heap], [Hoe(1), Hoe(2), Hoe(3), Hoe(4)]);
        Duel before = Copy(duel);

        Assert.False(CreateGame(duel.Setup).TryMove(duel, new DuelCommand(5, 0)));

        Assert.True(before.IsSameAs(duel));
    }

    [Fact]
    public void ATreasureInReachIsGoodForWhoeverPlaysNext()
    {
        Treasure[] treasures = [new("A", 6, 4), new("B", 13, 3), new("C", 13, 4), new("D", 13, 5), new("E", 11, 6)];
        Duel duel = Start([Shovel(1), Pick(2), Pick(2), Heap], [Hoe(1), Hoe(2), Hoe(3), Hoe(6)], treasures: treasures);
        DuelJudge judge = new(duel.Setup, Weights);

        Assert.Equal(new Judgment(Honey: 0, Reach: 200, End: 0), judge.Judge(duel, Side.Near));
        Assert.Equal(new Judgment(Honey: 0, Reach: -200, End: 0), judge.Judge(duel, Side.Far));

        // Nobody can reach it with one card any more.
        Play(duel, card: 3, hole: 0);
        Assert.Equal(default, judge.Judge(duel, Side.Near));
    }

    [Fact]
    public void HoneyAndTheEndCount()
    {
        Treasure[] treasures = [new("A", 1, 2), new("B", 1, 3), new("C", 1, 4), new("D", 1, 5)];
        Duel duel = Start([Shovel(1), Hammer, Pick(1), Pick(1)], [Hoe(1), Hoe(2), Hoe(3), Hoe(4)], treasures: treasures);
        DuelJudge judge = new(duel.Setup, Weights with { ReachPercent = 0 });
        Play(duel, card: 0, hole: 3);
        Assert.Equal(new Judgment(Honey: 500, Reach: 0, End: 0), judge.Judge(duel, Side.Near));

        Play(duel, card: 4, hole: 0);
        Play(duel, card: 1, Duel.EveryHole);
        Assert.Equal(Side.Far, duel.Winner);
        Assert.Equal(new Judgment(Honey: -400, Reach: 0, End: -1000), judge.Judge(duel, Side.Near));
    }

    private static DuelTurnGame CreateGame(DuelSetup setup)
    {
        return new DuelTurnGame(setup, new DuelJudge(setup, Weights));
    }
}
