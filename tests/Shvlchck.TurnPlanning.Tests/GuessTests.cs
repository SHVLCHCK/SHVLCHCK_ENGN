// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Samples.Tests.Guide;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnPlanning.Tests;

/// <summary>Lets the planner play when it does not know everything, with several guesses of what is hidden.</summary>
public sealed class GuessTests
{
    private static readonly TurnPlannerSettings Settings = new()
    {
        PlansKept = 20,
        PlansAnswered = 20,
        AnswersKept = 20,
        MostSituations = 10_000,
        AlmostEqual = 0,
    };

    /// <summary>A box with 5 coins and one with 4. The planner has a key for both.</summary>
    private static readonly BoxGame TwoBoxes = new([5, 4]);

    [Fact]
    public void ItChoosesWhatIsBestOnAverage()
    {
        BoxSituation keyForFive = GuessKeyFor(0);
        BoxSituation keyForFour = GuessKeyFor(1);

        // Whoever is sure of the key takes the box that would be lost.
        Assert.Equal([0], Plan(TwoBoxes, [keyForFive]).ChosenPlan.Moves);
        Assert.Equal([1], Plan(TwoBoxes, [keyForFour]).ChosenPlan.Moves);

        // The order of the guesses makes no difference.
        Assert.Equal([0], Plan(TwoBoxes, [keyForFour, keyForFive]).ChosenPlan.Moves);
        Assert.Equal([1], Plan(TwoBoxes, [keyForFive, keyForFour, keyForFour, keyForFour]).ChosenPlan.Moves);
    }

    [Fact]
    public void APlanSaysWhatComesOutInEachGuess()
    {
        TurnPlan<BoxSituation, int> plan = Plan(TwoBoxes, [GuessKeyFor(0), GuessKeyFor(1), GuessKeyFor(1), GuessKeyFor(1)]).ChosenPlan;

        Assert.Equal([1], plan.Moves);
        Assert.Equal([4 - 5, 4, 4, 4], plan.Outcomes.Select(outcome => outcome.Score));
        Assert.Equal([0, BoxGame.Pass, BoxGame.Pass, BoxGame.Pass], plan.Outcomes.Select(outcome => Assert.Single(outcome.Answer)));
        Assert.Equal((4 - 5 + 4 + 4 + 4) / 4, plan.Score);
        Assert.Equal([0], plan.Answer);
        Assert.Same(plan.Outcomes[0].Situation, plan.Situation);
        Assert.Equal([4, 5], plan.Situation.Coins);
        Assert.Equal([4, 0], plan.Outcomes[1].Situation.Coins);
    }

    [Fact]
    public void OneGuessIsTheSameAsNone()
    {
        RowGame game = CreateLongRow();
        TurnPlanner<RowSituation, RowEnd> without = new(game);
        without.Begin(game.Begin(), Settings, new RandomNumbers(3));
        without.Step(int.MaxValue);

        Assert.Equal(Describe(without), Describe(Plan(game, [game.Begin()], seed: 3)));
        Assert.All(without.Plans, plan => Assert.Single(plan.Outcomes));
    }

    [Fact]
    public void GuessesThatAreAllTheSameChangeNoScore()
    {
        RowGame game = CreateLongRow();
        TurnPlannerSettings enough = Settings with { MostSituations = 1_000_000 };

        TurnPlanner<RowSituation, RowEnd> one = Plan(game, [game.Begin()], enough);
        TurnPlanner<RowSituation, RowEnd> five = Plan(game, [.. Enumerable.Range(0, 5).Select(_ => game.Begin())], enough);

        Assert.Equal(one.Plans.Select(plan => plan.Score), five.Plans.Select(plan => plan.Score));
        Assert.Equal(one.ChosenPlan.Moves, five.ChosenPlan.Moves);
        Assert.True(five.SituationCount > one.SituationCount);
    }

    [Fact]
    public void WithoutAnswersOnlyTheFirstGuessCounts()
    {
        TurnPlanner<BoxSituation, int> planner = Plan(
            TwoBoxes, [GuessKeyFor(1), GuessKeyFor(1)], Settings with { PlansAnswered = 0 });

        Assert.Equal([0], planner.ChosenPlan.Moves);
        Assert.Empty(planner.ChosenPlan.Outcomes);
        Assert.False(planner.ChosenPlan.IsAnswered);
    }

    [Fact]
    public void ItNeverLooksAtMoreThanTheLimitAndAnswersAPlanInAllGuessesOrInNone()
    {
        int[] coins = [.. Enumerable.Range(0, 24).Select(number => number * 7 % 11)];

        for (int most = 1; most <= 600; most++)
        {
            TrickyRowGame game = new(coins, coinsInTurn: 4);

            TurnPlanner<RowSituation, RowEnd> planner = Plan(
                game, [game.Begin(), game.Begin(), game.Begin()], Settings with { MostSituations = most });

            Assert.InRange(planner.SituationCount, 1, most);
            Assert.Equal(planner.SituationCount, game.Tried);
            Assert.NotEmpty(planner.Plans);
            Assert.All(planner.Plans, plan => Assert.True(plan.Outcomes.Count is 0 or 3));
        }
    }

    [Fact]
    public void ThePartsInWhichItThinksChangeNothing()
    {
        RowGame game = CreateLongRow();
        RowSituation[] guesses = [game.Begin(), GuessLongRow(game, taken: 1), GuessLongRow(game, taken: 2)];
        TurnPlannerSettings settings = Settings with { MostSituations = 700, AlmostEqual = 3 };
        string expected = Describe(Plan(game, guesses, settings));

        foreach (int part in (int[])[1, 2, 3, 7, 50, 699])
        {
            Assert.Equal(expected, Describe(Plan(game, guesses, settings, part)));
        }
    }

    [Fact]
    public void AMoveThatOneGuessDoesNotAllowEndsTheTurnThere()
    {
        // This breaks the rule that every guess has what the side knows. It must not stop the game all the same.
        BoxSituation isOpenAlready = GuessKeyFor(1);
        isOpenAlready.IsOpen[0] = true;

        TurnPlan<BoxSituation, int> plan = Plan(TwoBoxes, [GuessKeyFor(1), isOpenAlready]).Plans.Single(plan => plan.Moves[0] == 0);

        Assert.Equal([5 - 4, 0], plan.Outcomes.Select(outcome => outcome.Score));
        Assert.Empty(plan.Outcomes[1].Answer);
    }

    [Fact]
    public void GuessesAreCopiedAndCanBeOtherOnesInTheNextTurn()
    {
        BoxSituation[] guesses = [GuessKeyFor(0), GuessKeyFor(0), GuessKeyFor(0)];
        TurnPlanner<BoxSituation, int> planner = new(TwoBoxes);
        planner.BeginWithGuesses(guesses, Settings, new RandomNumbers(0));

        foreach (BoxSituation guess in guesses)
        {
            guess.Keys[1][0] = false;
            guess.Keys[1][1] = true;
        }

        planner.Step(int.MaxValue);
        Assert.Equal([0], planner.ChosenPlan.Moves);

        planner.BeginWithGuesses(guesses[..2], Settings, new RandomNumbers(0));
        planner.Step(int.MaxValue);
        Assert.Equal([1], planner.ChosenPlan.Moves);
        Assert.Equal(2, planner.ChosenPlan.Outcomes.Count);

        planner.Begin(GuessKeyFor(0), Settings, new RandomNumbers(0));
        planner.Step(int.MaxValue);
        Assert.Equal([0], planner.ChosenPlan.Moves);
        Assert.Single(planner.ChosenPlan.Outcomes);
    }

    [Fact]
    public void ThinkingMakesNoGarbageOnceThereIsRoom()
    {
        RowGame game = CreateLongRow();
        TurnPlanner<RowSituation, RowEnd> planner = new(game);
        RowSituation[] guesses = [game.Begin(), GuessLongRow(game, taken: 1), GuessLongRow(game, taken: 2)];
        RandomNumbers random = new(0);

        GarbageCheck.AssertMakesNone(() =>
        {
            planner.BeginWithGuesses(guesses, Settings, random);
            planner.Step(int.MaxValue);
        });
    }

    [Fact]
    public void GuessesThatMakeNoSenseAreRefused()
    {
        BoxSituation otherTurn = GuessKeyFor(0);
        otherTurn.Turn = 1;

        Assert.Contains("at least one", Assert.Throws<ArgumentException>(() => Plan(TwoBoxes, [])).Message, StringComparison.Ordinal);
        Assert.Contains(
            "guess 1", Assert.Throws<ArgumentException>(() => Plan(TwoBoxes, [GuessKeyFor(0), otherTurn])).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => Plan(TwoBoxes, [GuessKeyFor(0)], Settings with { PlansKept = 0 }));
    }

    /// <summary>The planner has both keys, and the other side one of them.</summary>
    private static BoxSituation GuessKeyFor(int box)
    {
        BoxSituation situation = TwoBoxes.CreateSituation();
        Array.Fill(situation.Keys[0], true);
        situation.Keys[1][box] = true;
        return situation;
    }

    private static RowGame CreateLongRow()
    {
        return new RowGame([.. Enumerable.Range(0, 24).Select(number => number * 5 % 13)], coinsInTurn: 4);
    }

    /// <summary>A row from which some coins are missing at the right end.</summary>
    private static RowSituation GuessLongRow(RowGame game, int taken)
    {
        RowSituation situation = game.Begin();
        situation.Last -= taken;
        return situation;
    }

    private static TurnPlanner<TSituation, TMove> Plan<TSituation, TMove>(
        ITurnGame<TSituation, TMove> game, TSituation[] guesses, TurnPlannerSettings? settings = null, int part = int.MaxValue, int seed = 0)
        where TSituation : class
    {
        TurnPlanner<TSituation, TMove> planner = new(game);
        planner.BeginWithGuesses(guesses, settings ?? Settings, new RandomNumbers(seed));

        while (!planner.IsDone)
        {
            Assert.InRange(planner.Step(part), 0, part);
        }

        return planner;
    }

    private static string Describe(TurnPlanner<RowSituation, RowEnd> planner)
    {
        IEnumerable<string> plans = planner.Plans.Select(plan =>
            $"{string.Join(' ', plan.Moves)} | {string.Join(", ", plan.Outcomes.Select(outcome => $"{outcome.Score} {string.Join(' ', outcome.Answer)}"))} | {plan.Score}");
        return $"{planner.ChosenIndex} {planner.SituationCount}\n{string.Join('\n', plans)}";
    }
}
