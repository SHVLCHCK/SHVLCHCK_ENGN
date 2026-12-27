// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.TurnPlanning;
using Shvlchck.TurnedEarth.Tests.Rules;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>Lets the computer play many battles, and checks what must be true in all of them.</summary>
public sealed class ComputerTurnTests
{
    private const int StepsPerSecond = 60;
    private static readonly TurnPlannerSettings Quick = new()
    {
        PlansKept = 5,
        PlansAnswered = 3,
        AnswersKept = 1,
        MostSituations = 1500,
        AlmostEqual = 5,
    };

    [Fact]
    public void EveryCommandIsAllowedOnBothSidesAndTheLimitIsKept()
    {
        int turns = 0;
        int blows = 0;
        int specials = 0;
        int plannedAgain = 0;

        Parallel.For(0, 160, number =>
        {
            Battle battle = new(RandomBattles.Create(number));
            ComputerBattle computers = new(battle, number);

            while (battle.Winner is null && battle.Round <= 12)
            {
                (Side side, int round) = (battle.Turn, battle.Round);

                // The real rules throw when a command is not allowed.
                ComputerTurn turn = computers.PlayTurn(Quick);

                Assert.True(battle.Winner is not null || (battle.Turn, battle.Round) != (side, round), $"The turn never ended in battle {number}.");
                Assert.InRange(turn.Situations, 0, Quick.MostSituations);
                Interlocked.Increment(ref turns);
                Interlocked.Add(ref blows, turn.Commands.Count(command => command.Kind == CommandKind.Strike));
                Interlocked.Add(ref specials, turn.Commands.Count(command => command.Kind is CommandKind.Dig or CommandKind.Feed or CommandKind.Whistle));
                Interlocked.Add(ref plannedAgain, turn.PlanCount > 1 ? 1 : 0);
            }
        });

        // Without this, battles in which nothing happens would pass too.
        Assert.True(turns > 1000 && blows > 300 && specials > 50 && plannedAgain > 10, $"{turns} turns, {blows} blows, {specials} specials, {plannedAgain} times planned again.");
    }

    /// <summary>Something changes where the side sees nothing. It must plan the same, or else it would know what it cannot see.</summary>
    [Fact]
    public void HiddenChangesNeverChangeAPlan()
    {
        int changes = 0;

        Parallel.For(0, 400, half =>
        {
            int number = (half * 2) + 1;
            Battle battle = RandomBattles.Play(number, mostCommands: half % 40);
            Battle changed = battle.Copy();
            int changedThings = RandomBattles.ChangeWhatIsHidden(changed, battle.Turn, new Random(number));

            if (battle.Winner is null && changed.Winner is null)
            {
                Interlocked.Add(ref changes, changedThings);
                Assert.Equal(DescribePlans(battle), DescribePlans(changed));
            }
        });

        Assert.True(changes > 1000, $"Only {changes} things were changed.");
    }

    [Fact]
    public void TheSameSeedGivesTheSameBattle()
    {
        Assert.Equal(PlayNight(seed: 5), PlayNight(seed: 5));

        // Chance only chooses between plans that are almost equal, so not every seed makes a difference.
        Assert.True(Enumerable.Range(0, 6).AsParallel().Select(PlayNight).Distinct().Count() > 1);
    }

    [Fact]
    public void ThePartsInWhichItThinksChangeNothing()
    {
        Battle battle = new(TestFiles.Night.Battle);
        List<string> plans = [];

        foreach (int part in (int[])[1, 333, 100_000])
        {
            ComputerTurn turn = new(
                battle, new SideNotes(new SideView(battle, battle.Turn)), TestFiles.Night.Planning.ToJudgeSettings(), Quick, new RandomNumbers(1));

            while (!turn.IsDone)
            {
                turn.Step(part);
            }

            plans.Add(string.Join(' ', turn.Commands));
        }

        Assert.Single(plans.Distinct());
    }

    [Fact]
    public void ItExplainsItsThreeBestPlans()
    {
        Battle battle = new(TestFiles.Game.Battle);
        ComputerTurn turn = new ComputerBattle(battle).PlayTurn(ComputerBattle.GetSettings(ComputerLevel.Normal));

        Assert.Equal(3, turn.Explanation.Count);
        Assert.Single(turn.Explanation, plan => plan.IsChosen);
        Assert.Equal(turn.Explanation.OrderByDescending(plan => plan.Score), turn.Explanation);
        Assert.All(turn.Explanation, plan => Assert.NotEmpty(plan.Commands));

        // The reasons say how much each question changed, so together they are the change of the score.
        Assert.Single(turn.Explanation.Select(plan => plan.Score - plan.Reasons.Total).Distinct());
    }

    /// <summary>The night battle has the largest map of the game. The goal is at most one second for a whole turn of a side.</summary>
    [Theory]
    [InlineData("Easy")]
    [InlineData("Normal")]
    [InlineData("Hard")]
    public void NoLevelThinksLongerThanOneSecondOfTheGame(string name)
    {
        PlanningFile planning = TestFiles.Night.Planning;
        TurnPlannerSettings settings = planning.GetPlannerSettings(Enum.Parse<ComputerLevel>(name));

        Assert.InRange(ComputerPlayer.CountSteps(settings, planning.SituationsPerStep), 1, StepsPerSecond);
    }

    [Fact]
    public void AHarderLevelOnlyComparesMore()
    {
        TurnPlannerSettings[] levels = [.. Enum.GetValues<ComputerLevel>().Select(TestFiles.Game.Planning.GetPlannerSettings)];

        Assert.Equal(0, levels[0].PlansAnswered);
        Assert.All(levels.Zip(levels.Skip(1)), pair => Assert.True(
            pair.First.PlansKept < pair.Second.PlansKept
            && pair.First.PlansAnswered < pair.Second.PlansAnswered
            && pair.First.MostSituations < pair.Second.MostSituations));
    }

    private static string PlayNight(int seed)
    {
        Battle battle = new(TestFiles.Night.Battle);
        ComputerBattle computers = new(battle, seed, TestFiles.Night.Planning.ToJudgeSettings());
        List<BattleCommand> commands = [];

        while (battle.Winner is null && battle.Round <= 5)
        {
            commands.AddRange(computers.PlayTurn(Quick).Commands);
        }

        return string.Join('\n', commands);
    }

    private static string DescribePlans(Battle battle)
    {
        SideView view = new(battle, battle.Turn);
        SidePlanner planner = new(view, new SideNotes(view), ComputerBattle.CreateJudgeSettings(battle.Setup), Quick, new RandomNumbers(3));

        while (!planner.IsDone)
        {
            planner.Step(1000);
        }

        return string.Join('\n', planner.Explain(3).Select(plan => $"{plan.Score} {plan.Reasons} {string.Join(' ', plan.Commands)}"));
    }
}
