// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Rules;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Rules;

/// <summary>Checks the 11 rules in the order in which the plan names them.</summary>
public sealed class DuelRulesTests
{
    private static readonly Card[] Shovels = [Shovel(1), Shovel(2), Shovel(3), Shovel(4)];
    private static readonly Card[] Picks = [Pick(1), Pick(2), Pick(3), Pick(4)];
    private static readonly Card[] Mixed = [Shovel(6), Pick(1), Hoe(2), Shovel(1)];

    [Fact]
    public void TheTableHasFourHolesWithAnOpenTreasureEach()
    {
        Duel duel = Start(Shovels, Picks);

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            Treasure treasure = duel.Setup.Treasures[hole];
            Assert.Equal(new Hole(hole, 0, treasure.Depth, treasure.Worth, Tool.None, Hole.None), duel.GetHole(hole));
        }

        Assert.Equal(1, duel.HiddenTreasureCount);
    }

    [Fact]
    public void BothHoldFourCards()
    {
        Duel duel = Start(Shovels, Picks, [Hoe(1)]);

        Assert.Equal([0, 1, 2, 3], duel.GetHand(Side.Near).ToArray());
        Assert.Equal([4, 5, 6, 7], duel.GetHand(Side.Far).ToArray());
        Assert.Equal(1, duel.DeckCount);
    }

    [Fact]
    public void ACardDigsAsDeepAsItsNumberAndAnotherOneIsDrawn()
    {
        Duel duel = Start(Shovels, Picks, [Hoe(1), Hoe(2)]);

        PlayOutcome outcome = Play(duel, card: 1, hole: 2);

        Assert.Equal(new HoleChange(HoleChangeKind.Digs, 2, 9, 4), outcome.Holes[2]);
        Assert.Equal(HoleChangeKind.None, outcome.Holes[0].Kind);
        Assert.Equal(2, duel.GetHole(2).Dug);
        Assert.Equal(7, duel.GetHole(2).Left);
        Assert.Equal(Tool.Shovel, duel.GetHole(2).LastTool);
        Assert.Equal([0, 2, 3, 8], duel.GetHand(Side.Near).ToArray());
        Assert.Equal([1], duel.GetPlayed().ToArray());
        Assert.Equal(Side.Far, duel.Turn);
    }

    [Fact]
    public void WhoReachesTheTreasureExactlyTakesIt()
    {
        Duel duel = Start(Mixed, [Pick(1), Hoe(2), Hoe(3), Hoe(4)]);
        Play(duel, card: 0, hole: 0);

        PlayOutcome outcome = Play(duel, card: 4, hole: 0);

        Assert.Equal(HoleChangeKind.Takes, outcome.Holes[0].Kind);
        Assert.Equal(2, duel.GetHoney(Side.Far));
        Assert.Equal(0, duel.GetHoney(Side.Near));
        Assert.Equal(Side.Far, duel.GetOwner(0));
        Assert.Null(duel.GetOwner(1));
    }

    [Fact]
    public void WhoDigsTooDeepGivesTheTreasureToTheOther()
    {
        Duel duel = Start(Mixed, [Pick(1), Hoe(2), Hoe(3), Hoe(4)]);
        Play(duel, card: 0, hole: 0);

        PlayOutcome outcome = Play(duel, card: 5, hole: 0);

        Assert.Equal(new HoleChange(HoleChangeKind.CavesIn, 8, 7, 2), outcome.Holes[0]);
        Assert.Equal(2, duel.GetHoney(Side.Near));
        Assert.Equal(0, duel.GetHoney(Side.Far));
        Assert.Equal(Side.Near, duel.GetOwner(0));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void TheNextTreasureComesAndItsHoleBeginsAtNothing(int card)
    {
        Duel duel = Start(Mixed, [Pick(1), Hoe(2), Hoe(3), Hoe(4)]);
        Play(duel, card: 0, hole: 0);

        Play(duel, card, hole: 0);

        Assert.Equal(new Hole(4, 0, 11, 6, Tool.None, Hole.None), duel.GetHole(0));
        Assert.Equal(0, duel.HiddenTreasureCount);
    }

    [Fact]
    public void TheSameToolAgainAsksForOneMoreCard()
    {
        Duel duel = Start(Shovels, [Shovel(5), Shovel(1), Pick(1), Pick(2)], [Hoe(1), Hoe(2), Hoe(3), Hoe(4)]);
        Assert.False(Play(duel, card: 0, hole: 3).PlaysOnceMore);

        // The far side uses the shovel after the near side did. Whose card it was makes no difference.
        Assert.True(Play(duel, card: 4, hole: 3).PlaysOnceMore);
        Assert.Equal(Side.Far, duel.Turn);
        Assert.True(duel.MustPlayOnceMore);
        Assert.Equal([5, 6, 7], duel.GetHand(Side.Far).ToArray());

        Assert.True(Play(duel, card: 5, hole: 3).PlaysOnceMore);
        Assert.False(Play(duel, card: 6, hole: 0).PlaysOnceMore);
        Assert.Equal(Side.Near, duel.Turn);
        Assert.Equal([7, 9, 10, 11], duel.GetHand(Side.Far).ToArray());
    }

    [Fact]
    public void TheSameToolAsksForOneMoreCardAlsoWhenItTakesTheTreasure()
    {
        Duel duel = Start(Mixed, [Shovel(1), Hoe(2), Hoe(3), Hoe(4)], [Hoe(1), Hoe(1)]);
        Play(duel, card: 0, hole: 0);

        PlayOutcome outcome = Play(duel, card: 4, hole: 0);

        Assert.Equal(HoleChangeKind.Takes, outcome.Holes[0].Kind);
        Assert.True(outcome.PlaysOnceMore);
        Assert.Equal(Side.Far, duel.Turn);
    }

    [Fact]
    public void ANewTreasureForgetsTheToolOfTheOneBefore()
    {
        Duel duel = Start([Shovel(6), Shovel(1), Hoe(2), Shovel(2)], [Pick(1), Shovel(2), Hoe(3), Hoe(4)]);
        Play(duel, card: 0, hole: 0);
        Play(duel, card: 4, hole: 0);

        Assert.False(Play(duel, card: 1, hole: 0).PlaysOnceMore);
    }

    [Fact]
    public void WithoutAnotherCardTheTurnEndsAlthoughTheToolIsTheSame()
    {
        Duel duel = Start(Shovels, [Shovel(1), Pick(1), Pick(1), Pick(1)]);
        Play(duel, card: 0, hole: 3);
        Play(duel, card: 4, hole: 0);
        Play(duel, card: 1, hole: 3);
        Play(duel, card: 2, hole: 3);

        // The last card of the near hand has the same tool too.
        PlayOutcome outcome = Play(duel, card: 3, hole: 0);

        Assert.False(outcome.PlaysOnceMore);
        Assert.Equal(Side.Far, duel.Turn);
    }

    [Fact]
    public void AHeapMakesATreasureDeeperAlsoInAHoleAtNothing()
    {
        Duel duel = Start([Heap, Heap, Heap, Heap], Shovels, [Heap, Heap]);

        PlayOutcome outcome = Play(duel, card: 0, hole: 0);

        Assert.Equal(new HoleChange(HoleChangeKind.ThrowsBack, 0, 11, 2), outcome.Holes[0]);
        Assert.False(outcome.PlaysOnceMore);
        Assert.Equal(11, duel.GetHole(0).Depth);
        Play(duel, card: 4, hole: 0);
        Play(duel, card: 1, hole: 0);
        Assert.Equal(new Hole(0, 1, 15, 2, Tool.Shovel, Hole.None), duel.GetHole(0));
    }

    [Fact]
    public void ACardWithoutAToolDoesNotChangeWhichToolWasLast()
    {
        Duel duel = Start([Shovel(1), Heap, Claw, Heap], [Cake, Shovel(2), Hoe(1), Hoe(1)], [Hoe(1), Hoe(1), Hoe(1)]);
        Play(duel, card: 0, hole: 3);
        Assert.False(Play(duel, card: 4, hole: 3).PlaysOnceMore);
        Assert.False(Play(duel, card: 2, hole: 3, digs: 2).PlaysOnceMore);

        Assert.True(Play(duel, card: 5, hole: 3).PlaysOnceMore);
    }

    [Fact]
    public void TheDuelEndsWhenAllCardsArePlayed()
    {
        Duel duel = Start([Shovel(1), Shovel(1), Shovel(1), Shovel(1)], [Pick(1), Pick(1), Pick(1), Pick(1)]);

        for (int count = 1; count <= 8; count++)
        {
            Assert.False(duel.IsOver);
            Assert.Equal(count == 8, Play(duel, duel.GetHand(duel.Turn)[0], hole: 3).EndsDuel);
        }

        Assert.True(duel.IsOver);
        Assert.True(duel.GetHole(0).HasTreasure);
        Assert.Equal(8, duel.PlayedCount);
        Assert.Empty(ListCommands(duel));
        Assert.Equal(Refusal.DuelIsOver, DuelRules.Check(duel, new DuelCommand(0, 0)));
    }

    [Fact]
    public void TheDuelEndsAtOnceWhenNoTreasureIsLeft()
    {
        Treasure[] shallow = [new("A", 1, 2), new("B", 1, 2), new("C", 1, 2), new("D", 1, 2)];
        Duel duel = Start([Shovel(1), Shovel(1), Shovel(1), Hoe(1)], [Pick(1), Pick(1), Pick(1), Pick(1)], [Hoe(2)], shallow);
        Play(duel, card: 0, hole: 0);
        Play(duel, card: 4, hole: 1);
        Assert.Equal(Refusal.NoTreasure, DuelRules.Check(duel, new DuelCommand(1, 0)));
        Play(duel, card: 1, hole: 2);

        PlayOutcome outcome = Play(duel, card: 5, hole: 3);

        Assert.True(outcome.EndsDuel);
        Assert.True(duel.IsOver);
        Assert.Equal(2, duel.GetHand(Side.Far).Length);
    }

    [Fact]
    public void WhoHasMoreHoneyWins()
    {
        Treasure[] shallow = [new("A", 1, 2), new("B", 1, 5), new("C", 1, 2), new("D", 1, 2)];
        Duel duel = Start([Shovel(1), Shovel(1), Shovel(1), Hoe(1)], [Pick(1), Pick(1), Pick(1), Pick(1)], treasures: shallow);
        Play(duel, card: 0, hole: 0);
        Play(duel, card: 4, hole: 1);
        Play(duel, card: 1, hole: 2);
        Assert.Null(duel.Winner);
        Play(duel, card: 5, hole: 3);

        Assert.Equal(Side.Far, duel.Winner);
    }

    [Theory]
    [InlineData((int)Side.Near)]
    [InlineData((int)Side.Far)]
    public void WhoBeganWinsWhenBothHaveTheSame(int beginner)
    {
        Treasure[] shallow = [new("A", 1, 2), new("B", 1, 2), new("C", 1, 2), new("D", 1, 2)];
        DuelSetup setup = new([.. Enumerable.Repeat(Shovel(1), 8)], shallow, Numbers, HandSize);
        Duel duel = Duel.DealInOrder(setup, (Side)beginner);

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            Play(duel, duel.GetHand(duel.Turn)[0], hole);
        }

        Assert.Equal(duel.GetHoney(Side.Near), duel.GetHoney(Side.Far));
        Assert.Equal((Side)beginner, duel.Winner);
    }

    [Fact]
    public void AnythingElseIsRefusedAndChangesNothing()
    {
        Duel duel = Start([Shovel(1), Claw, Hammer, Heap], Picks, [Hoe(1)]);
        Duel before = Copy(duel);

        (DuelCommand Command, Refusal Refusal)[] cases =
        [
            (new DuelCommand(4, 0), Refusal.NotInHand),
            (new DuelCommand(8, 0), Refusal.NotInHand),
            (new DuelCommand(-1, 0), Refusal.NotInHand),
            (new DuelCommand(1000, 0), Refusal.NotInHand),
            (new DuelCommand(0, 4), Refusal.WrongHole),
            (new DuelCommand(0, Duel.EveryHole), Refusal.WrongHole),
            (new DuelCommand(2, 1), Refusal.WrongHole),
            (new DuelCommand(0, 0, Digs: 2), Refusal.WrongDepth),
            (new DuelCommand(1, 0), Refusal.WrongDepth),
            (new DuelCommand(1, 0, Digs: 7), Refusal.WrongDepth),
        ];

        foreach ((DuelCommand command, Refusal refusal) in cases)
        {
            Assert.Equal(refusal, DuelRules.Check(duel, command));
            Assert.Throws<InvalidOperationException>(() => DuelRules.Play(duel, command));
        }

        Assert.True(duel.IsSameAs(before));
    }

    [Fact]
    public void AnImpossibleSetupSaysWhatIsWrong()
    {
        DuelSetup setup = new([Shovel(1)], [new("A", 1, 1)], Numbers with { ClawLeast = 7 }, HandSize);

        Assert.Equal(3, setup.FindMistakes().Count);
        Assert.Throws<ArgumentException>(() => new Duel(setup));
    }
}
