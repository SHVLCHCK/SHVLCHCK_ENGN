// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Planning;
using static Shvlchck.TurnedEarth.Tests.Planning.RowGame;

namespace Shvlchck.TurnedEarth.Tests.Planning;

/// <summary>Lets the planner play a game that is not Turned Earth.</summary>
public sealed class TurnPlannerTests
{
    private static readonly PlannerSettings WithoutAnswer = new(PlansKept: 20, PlansAnswered: 0, AnswersKept: 1, MostSituations: 1000, AlmostEqual: 0);
    private static readonly PlannerSettings WithAnswer = WithoutAnswer with { PlansAnswered = 20, AnswersKept = 20 };

    [Fact]
    public void WithoutAnAnswerItTakesTheMostAndWithOneItThinksFurther()
    {
        int[] coins = [4, 9, 1, 3];

        // Whoever takes the 4 leaves the 9 to the other one.
        Assert.Equal([End.Left], Plan(new RowGame(coins), WithoutAnswer).Plans[0].Moves);
        TurnPlan<RowSituation, End> plan = Plan(new RowGame(coins), WithAnswer).Plans[0];

        Assert.Equal([End.Right], plan.Moves);
        Assert.Equal([End.Left], plan.Answer);
        Assert.Equal(3 - 4, plan.Score);
    }

    [Fact]
    public void ItFindsTheBestTurnWithSeveralMoves()
    {
        // Two worthless coins hide the best one.
        TurnPlanner<RowSituation, End> planner = Plan(new RowGame([0, 0, 50, 1, 2, 3], coinsInTurn: 3), WithoutAnswer);

        Assert.Equal([End.Left, End.Left, End.Left], planner.Plans[0].Moves);
        Assert.Equal(50, planner.Plans[0].Score);
    }

    [Fact]
    public void ItNeverLooksAtMoreThanTheLimitAndAlwaysHasAPlan()
    {
        int[] coins = [.. Enumerable.Range(0, 24).Select(number => number * 7 % 11)];

        for (int most = 1; most <= 400; most++)
        {
            RowGame game = new(coins, coinsInTurn: 4);

            TurnPlanner<RowSituation, End> planner = Plan(game, WithAnswer with { MostSituations = most });

            Assert.True(planner.IsDone);
            Assert.InRange(planner.Situations, 1, most);
            Assert.Equal(planner.Situations, game.Tried);
            Assert.NotEmpty(planner.Plans);
        }
    }

    [Fact]
    public void ThePartsInWhichItThinksChangeNothing()
    {
        int[] coins = [.. Enumerable.Range(0, 24).Select(number => number * 5 % 13)];
        PlannerSettings settings = WithAnswer with { MostSituations = 300, AlmostEqual = 3 };
        string expected = Describe(Plan(new RowGame(coins, coinsInTurn: 4), settings));

        foreach (int part in (int[])[1, 2, 3, 7, 50, 299])
        {
            Assert.Equal(expected, Describe(Plan(new RowGame(coins, coinsInTurn: 4), settings, part)));
        }
    }

    [Fact]
    public void ChanceChoosesOnlyBetweenPlansThatAreAlmostEqual()
    {
        int[] coins = [5, 0, 4];

        Assert.Equal([End.Left], ListChoices(coins, almostEqual: 0));
        Assert.Equal([End.Left, End.Right], ListChoices(coins, almostEqual: 1));
        Assert.Equal([End.Left], ListChoices([5, 0, 3], almostEqual: 1));
    }

    [Fact]
    public void MovesThatTurnOutToBeImpossibleAreLeftOut()
    {
        TurnPlanner<RowSituation, End> planner = Plan(new RowGame([4, 9, 1, 3], coinsInTurn: 2) { HasImpossibleMoves = true }, WithAnswer);

        Assert.All(planner.Plans, plan => Assert.DoesNotContain(End.Middle, plan.Moves.Concat(plan.Answer)));
        Assert.Equal(2, planner.Plans[0].Moves.Count);
    }

    [Fact]
    public void WhereNothingIsPossibleThePlanIsEmpty()
    {
        Assert.Empty(Plan(new RowGame([]), WithAnswer).Plans[0].Moves);
        Assert.Empty(Plan(new RowGame([1, 2]) { IsStuck = true }, WithAnswer).Plans[0].Moves);
    }

    [Fact]
    public void ItCanBeUsedAgainForTheNextTurn()
    {
        RowGame game = new([4, 9, 1, 3]);
        TurnPlanner<RowSituation, End> planner = Plan(game, WithAnswer);
        RowSituation next = game.Begin();
        Assert.True(game.TryMove(next, planner.Plans[planner.Chosen].Moves[0]));

        planner.Begin(next, WithAnswer, new RandomNumbers(0));
        planner.Step(int.MaxValue);

        // The other one takes the 4, because the 1 would leave the 9.
        Assert.Equal([End.Left], planner.Plans[planner.Chosen].Moves);
    }

    private static TurnPlanner<RowSituation, End> Plan(RowGame game, PlannerSettings settings, int part = int.MaxValue, int seed = 0)
    {
        TurnPlanner<RowSituation, End> planner = new(game);
        planner.Begin(game.Begin(), settings, new RandomNumbers(seed));

        while (!planner.IsDone)
        {
            Assert.InRange(planner.Step(part), 0, part);
        }

        return planner;
    }

    private static IEnumerable<End> ListChoices(int[] coins, int almostEqual)
    {
        return Enumerable.Range(0, 40)
            .Select(seed => Plan(new RowGame(coins), WithoutAnswer with { AlmostEqual = almostEqual }, seed: seed))
            .Select(planner => planner.Plans[planner.Chosen].Moves[0])
            .Distinct()
            .Order();
    }

    private static string Describe(TurnPlanner<RowSituation, End> planner)
    {
        IEnumerable<string> plans = planner.Plans.Select(plan => $"{string.Join(' ', plan.Moves)} | {string.Join(' ', plan.Answer)} | {plan.Score}");
        return $"{planner.Chosen} {planner.Situations}\n{string.Join('\n', plans)}";
    }
}
