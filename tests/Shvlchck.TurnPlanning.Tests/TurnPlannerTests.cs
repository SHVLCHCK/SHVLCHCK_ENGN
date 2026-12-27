// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Samples.Tests.Guide;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnPlanning.Tests;

/// <summary>Lets the planner play the small game of the guide.</summary>
public sealed class TurnPlannerTests
{
    private static readonly TurnPlannerSettings WithoutAnswer = new()
    {
        PlansKept = 20,
        PlansAnswered = 0,
        AnswersKept = 1,
        MostSituations = 1000,
        AlmostEqual = 0,
    };

    private static readonly TurnPlannerSettings WithAnswer = WithoutAnswer with { PlansAnswered = 20, AnswersKept = 20 };

    [Fact]
    public void WithoutAnAnswerItTakesTheMostAndWithOneItThinksFurther()
    {
        int[] coins = [4, 9, 1, 3];

        // Whoever takes the 4 leaves the 9 to the other one.
        Assert.Equal([RowEnd.Left], Plan(coins, WithoutAnswer).ChosenPlan.Moves);
        TurnPlan<RowSituation, RowEnd> plan = Plan(coins, WithAnswer).ChosenPlan;

        Assert.Equal([RowEnd.Right], plan.Moves);
        Assert.Equal([RowEnd.Left], plan.Answer);
        Assert.True(plan.IsAnswered);
        Assert.Equal(3 - 4, plan.Score);
        Assert.Equal([4, 3], plan.Situation.Points.OrderDescending());
    }

    [Fact]
    public void ItFindsTheBestTurnWithSeveralMoves()
    {
        // Two worthless coins hide the best one.
        TurnPlanner<RowSituation, RowEnd> planner = Plan([0, 0, 50, 1, 2, 3], WithoutAnswer, coinsInTurn: 3);

        Assert.Equal([RowEnd.Left, RowEnd.Left, RowEnd.Left], planner.Plans[0].Moves);
        Assert.Equal(50, planner.Plans[0].Score);
    }

    [Fact]
    public void ItNeverLooksAtMoreThanTheLimitAndAlwaysHasAPlan()
    {
        int[] coins = [.. Enumerable.Range(0, 24).Select(number => number * 7 % 11)];

        for (int most = 1; most <= 400; most++)
        {
            TrickyRowGame game = new(coins, coinsInTurn: 4);

            TurnPlanner<RowSituation, RowEnd> planner = Plan(game, game.Begin(), WithAnswer with { MostSituations = most });

            Assert.True(planner.IsDone);
            Assert.InRange(planner.SituationCount, 1, most);
            Assert.Equal(planner.SituationCount, game.Tried);
            Assert.NotEmpty(planner.Plans);
        }
    }

    [Fact]
    public void ThePartsInWhichItThinksChangeNothing()
    {
        int[] coins = [.. Enumerable.Range(0, 24).Select(number => number * 5 % 13)];
        TurnPlannerSettings settings = WithAnswer with { MostSituations = 300, AlmostEqual = 3 };
        string expected = Describe(Plan(coins, settings, coinsInTurn: 4));

        foreach (int part in (int[])[1, 2, 3, 7, 50, 299])
        {
            Assert.Equal(expected, Describe(Plan(coins, settings, coinsInTurn: 4, part)));
        }
    }

    [Fact]
    public void ChanceChoosesOnlyBetweenPlansThatAreAlmostEqual()
    {
        int[] coins = [5, 0, 4];

        Assert.Equal([RowEnd.Left], ListChoices(coins, almostEqual: 0));
        Assert.Equal([RowEnd.Left, RowEnd.Right], ListChoices(coins, almostEqual: 1));
        Assert.Equal([RowEnd.Left], ListChoices([5, 0, 3], almostEqual: 1));
    }

    [Fact]
    public void MovesThatTurnOutToBeImpossibleAreLeftOut()
    {
        TrickyRowGame game = new([4, 9, 1, 3], coinsInTurn: 2);
        TurnPlanner<RowSituation, RowEnd> planner = Plan(game, game.Begin(), WithAnswer);

        Assert.All(planner.Plans, plan => Assert.DoesNotContain(TrickyRowGame.Middle, plan.Moves.Concat(plan.Answer)));
        Assert.Equal(2, planner.Plans[0].Moves.Count);
    }

    [Fact]
    public void WhereNothingIsPossibleThePlanIsEmpty()
    {
        TrickyRowGame stuck = new([1, 2]) { IsStuck = true };

        Assert.Empty(Plan([], WithAnswer).ChosenPlan.Moves);
        Assert.Empty(Plan(stuck, stuck.Begin(), WithAnswer).ChosenPlan.Moves);
    }

    [Fact]
    public void ItCanBeUsedAgainForTheNextTurn()
    {
        RowGame game = new([4, 9, 1, 3]);
        TurnPlanner<RowSituation, RowEnd> planner = Plan(game, game.Begin(), WithAnswer);
        RowSituation next = game.Begin();
        Assert.True(game.TryMove(next, planner.ChosenPlan.Moves[0]));

        planner.Begin(next, WithAnswer, new RandomNumbers(0));
        planner.Step(int.MaxValue);

        // The other one takes the 4, because the 1 would leave the 9.
        Assert.Equal([RowEnd.Left], planner.ChosenPlan.Moves);
    }

    [Fact]
    public void ThereIsNoPlanBeforeItIsDone()
    {
        RowGame game = new([4, 9, 1, 3]);
        TurnPlanner<RowSituation, RowEnd> planner = new(game);
        Assert.Throws<InvalidOperationException>(() => planner.ChosenPlan);

        planner.Begin(game.Begin(), WithAnswer, new RandomNumbers(0));
        planner.Step(1);

        Assert.False(planner.IsDone);
        Assert.Contains("Call Begin", Assert.Throws<InvalidOperationException>(() => planner.ChosenPlan).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThinkingMakesNoGarbageOnceThereIsRoom()
    {
        RowGame game = new([.. Enumerable.Range(0, 24).Select(number => number * 5 % 13)], coinsInTurn: 3);
        TurnPlanner<RowSituation, RowEnd> planner = new(game);
        RowSituation start = game.Begin();
        RandomNumbers random = new(0);

        GarbageCheck.AssertMakesNone(() =>
        {
            planner.Begin(start, WithAnswer, random);
            planner.Step(int.MaxValue);
        });
    }

    [Fact]
    public void SettingsInCodeHaveTheSameLimitsAsInAFile()
    {
        SettingsLimits.AssertSameAsInAFile(WithAnswer, settings => settings.ThrowIfWrong());
        RowGame game = new([1]);

        Assert.Throws<ArgumentException>(
            () => new TurnPlanner<RowSituation, RowEnd>(game).Begin(game.Begin(), WithAnswer with { PlansKept = 0 }, new RandomNumbers(0)));
    }

    private static TurnPlanner<RowSituation, RowEnd> Plan(
        int[] coins, TurnPlannerSettings settings, int coinsInTurn = 1, int part = int.MaxValue, int seed = 0)
    {
        RowGame game = new(coins, coinsInTurn);
        return Plan(game, game.Begin(), settings, part, seed);
    }

    private static TurnPlanner<RowSituation, RowEnd> Plan(
        ITurnGame<RowSituation, RowEnd> game, RowSituation start, TurnPlannerSettings settings, int part = int.MaxValue, int seed = 0)
    {
        TurnPlanner<RowSituation, RowEnd> planner = new(game);
        planner.Begin(start, settings, new RandomNumbers(seed));

        while (!planner.IsDone)
        {
            Assert.InRange(planner.Step(part), 0, part);
        }

        return planner;
    }

    private static IEnumerable<RowEnd> ListChoices(int[] coins, int almostEqual)
    {
        return Enumerable.Range(0, 40)
            .Select(seed => Plan(coins, WithoutAnswer with { AlmostEqual = almostEqual }, seed: seed).ChosenPlan.Moves[0])
            .Distinct()
            .Order();
    }

    private static string Describe(TurnPlanner<RowSituation, RowEnd> planner)
    {
        IEnumerable<string> plans = planner.Plans.Select(plan => $"{string.Join(' ', plan.Moves)} | {string.Join(' ', plan.Answer)} | {plan.Score}");
        return $"{planner.ChosenIndex} {planner.SituationCount}\n{string.Join('\n', plans)}";
    }
}
