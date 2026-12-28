// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Tests.Shared;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Opponent;

/// <summary>Lets the computer plan in situations in which everybody can say what is right, and checks that it is fair.</summary>
public sealed class ComputerPlayerTests
{
    private static readonly Card[] SmallCards = [Hoe(1), Hoe(1), Hoe(2), Hoe(2)];
    private static readonly PlanningFile Planning = TestFiles.Game.Planning;

    public static TheoryData<int> Levels => [.. Enum.GetValues<ComputerLevel>().Select(level => (int)level)];

    [Theory]
    [MemberData(nameof(Levels))]
    public void ItTakesATreasureThatItCanReach(int level)
    {
        Treasure[] treasures = [new("A", 13, 2), new("B", 12, 3), new("C", 5, 4), new("D", 13, 5), new("E", 13, 5)];
        Duel duel = Start([Shovel(5), Shovel(2), Pick(3), Pick(1)], SmallCards, CreateDeck(), treasures);

        Assert.Equal([new DuelCommand(0, 2)], Plan(duel, (ComputerLevel)level).Commands);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void ItUsesTwoCardsWithTheSameToolToReachATreasure(int level)
    {
        Treasure[] treasures = [new("A", 13, 2), new("B", 9, 5), new("C", 13, 4), new("D", 13, 2), new("E", 13, 5)];
        Duel duel = Start([Shovel(5), Pick(1), Shovel(3), Heap], [Hoe(6), Hoe(6), Hoe(5), Hoe(4)], CreateDeck(), treasures);
        Play(duel, card: 2, hole: 1);
        Play(duel, card: 4, hole: 0);

        // The hole is 3 of 9 deep, and no card digs 6. But the shovel was there last, so with a shovel one more card follows.
        IReadOnlyList<DuelCommand> commands = Plan(duel, (ComputerLevel)level).Commands;
        Assert.True(commands.Count >= 2);
        Assert.All(commands.Take(2), command => DuelRules.Play(duel, command));
        Assert.Equal(5, duel.GetHoney(Side.Near));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void ItLetsNoHoleCaveInWhenThereIsAnotherWay(int level)
    {
        Treasure[] treasures = [new("A", 2, 5), new("B", 2, 5), new("C", 2, 5), new("D", 13, 2), new("E", 13, 5)];
        Duel duel = Start([Shovel(6), Pick(6), Pick(5), Shovel(5)], SmallCards, CreateDeck(), treasures);

        Assert.All(Plan(duel, (ComputerLevel)level).Commands, command => Assert.Equal(3, command.Hole));
    }

    /// <summary>On the easy level it does this, and that is the difference.</summary>
    [Theory]
    [InlineData((int)ComputerLevel.Normal)]
    [InlineData((int)ComputerLevel.Hard)]
    public void ItLeavesNoGoodTreasureOneCardAway(int level)
    {
        Treasure[] treasures = [new("A", 9, 5), new("B", 13, 2), new("C", 13, 2), new("D", 13, 2), new("E", 13, 5)];
        Duel duel = Start([Shovel(3), Pick(3), Pick(4), Hoe(3)], [Shovel(6), Pick(6), Hoe(6), Hoe(5)], CreateDeck(), treasures);

        Assert.All(Plan(duel, (ComputerLevel)level).Commands, command => Assert.NotEqual(0, command.Hole));
    }

    /// <summary>What the computer cannot know may be anything: it plans the same, thinks the same and expects the same.</summary>
    [Theory]
    [MemberData(nameof(Levels))]
    public void WhatIsHiddenNeverChangesAPlan(int level)
    {
        DuelSetup setup = CreateFullSetup(CardKind.Bees);
        DuelGuesser guesser = new(setup);

        for (int seed = 1; seed <= 12; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, Side.Near);
            RandomNumbers choices = new(seed);
            Enumerable.Range(0, seed * 2).ToList().ForEach(_ => PlayAnything(duel, choices));

            if (duel.IsOver)
            {
                continue;
            }

            // The same table with another hand, another deck and other treasures to come.
            Duel other = new(setup);
            guesser.Guess(See(duel), choices, [other]);
            Assert.False(duel.GetHand(duel.Turn.GetOther()).SequenceEqual(other.GetHand(duel.Turn.GetOther())));

            AssertSame(Plan(duel, (ComputerLevel)level), Plan(other, (ComputerLevel)level));
        }
    }

    /// <summary>A shorter wait would tell the player something about the cards.</summary>
    [Theory]
    [MemberData(nameof(Levels))]
    public void ItAlwaysThinksForTheSameNumberOfSteps(int level)
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        ComputerPlayer computer = new(setup, Planning, seed: 5);
        HashSet<int> counts = [];

        for (int seed = 1; seed <= 6; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, Side.Near);
            RandomNumbers choices = new(seed);
            Enumerable.Range(0, seed * 3).ToList().ForEach(_ => PlayAnything(duel, choices));
            computer.BeginPlan(See(duel), (ComputerLevel)level);
            int steps = 0;

            for (; !computer.IsReady; steps++)
            {
                computer.Think();
            }

            counts.Add(steps);
        }

        Assert.Equal([Planning.CountSteps((ComputerLevel)level)], counts);
    }

    [Fact]
    public void ItsReasonsAddUpToTheScore()
    {
        Duel duel = Duel.Deal(CreateFullSetup(CardKind.Hammer), seed: 8, Side.Near);

        IReadOnlyList<PlanReason> plans = Plan(duel, ComputerLevel.Hard).Explanation;

        Assert.Equal(3, plans.Count);
        Assert.Single(plans, plan => plan.IsChosen);
        Assert.All(plans, plan => Assert.Equal(Planning.Levels.Hard.Guesses, plan.Answers.Count));

        // Each reason is rounded on its own.
        Assert.All(plans, plan => Assert.InRange(plan.Score - plan.Reasons.Score, -3, 3));
    }

    [Fact]
    public void ThinkingMakesNoGarbage()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        DuelPlanner planner = Planning.CreatePlanner(setup, ComputerLevel.Hard);
        SideView view = See(Duel.Deal(setup, seed: 8, Side.Near));
        RandomNumbers random = new(1);

        GarbageCheck.AssertMakesNone(() =>
        {
            planner.Begin(view, random);

            while (!planner.IsDone)
            {
                planner.Step(Planning.SituationsPerStep);
            }
        });
    }

    [Fact]
    public void ItPlansOnlyInItsOwnTurn()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Bees);
        SideView view = new(setup, Side.Far);
        view.Update(Duel.Deal(setup, seed: 1, Side.Near));

        Assert.Throws<ArgumentException>(() => new ComputerPlayer(setup, Planning, seed: 1).BeginPlan(view, ComputerLevel.Easy));
    }

    [Fact]
    public void ATreasureAndTheSpectaclesShowSomethingNew()
    {
        Treasure[] treasures = [new("A", 5, 2), new("B", 8, 3), new("C", 9, 4), new("D", 10, 5), new("E", 11, 6)];
        Duel duel = Start([Shovel(5), Shovel(2), Spectacles, Heap], SmallCards, CreateDeck(), treasures);

        Assert.Equal([true, false, true, false], [Shows(0, 0), Shows(1, 0), Shows(2, Duel.EveryHole), Shows(3, 0)]);

        bool Shows(int card, int hole)
        {
            return ComputerPlayer.HasShownSomethingNew(duel.Setup, DuelRules.Foresee(duel, new DuelCommand(card, hole)));
        }
    }

    private static Card[] CreateDeck()
    {
        return [.. Enumerable.Range(1, 6).SelectMany(number => (Card[])[Shovel(number), Pick(number), Hoe(number)])];
    }

    private static ComputerPlayer Plan(Duel duel, ComputerLevel level)
    {
        ComputerPlayer computer = new(duel.Setup, Planning, seed: 3);
        computer.BeginPlan(See(duel), level);

        while (!computer.IsReady)
        {
            computer.Think();
        }

        return computer;
    }

    private static SideView See(Duel duel)
    {
        SideView view = new(duel.Setup, duel.Turn);
        view.Update(duel);
        return view;
    }

    private static void PlayAnything(Duel duel, RandomNumbers choices)
    {
        if (!duel.IsOver)
        {
            DuelRules.Play(duel, choices.Pick(ListCommands(duel)));
        }
    }

    private static void AssertSame(ComputerPlayer expected, ComputerPlayer actual)
    {
        Assert.Equal(expected.Commands, actual.Commands);
        Assert.Equal(expected.Situations, actual.Situations);

        foreach ((PlanReason first, PlanReason second) in expected.Explanation.Zip(actual.Explanation))
        {
            Assert.Equal((first.Score, first.Reasons, first.IsChosen), (second.Score, second.Reasons, second.IsChosen));
            Assert.Equal(first.Commands, second.Commands);
            Assert.Equal(first.Answers, second.Answers);
        }
    }
}
