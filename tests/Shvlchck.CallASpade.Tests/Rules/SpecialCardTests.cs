// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Rules;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Rules;

/// <summary>Checks the cards that the guests bring.</summary>
public sealed class SpecialCardTests
{
    private static readonly Card[] Picks = [Pick(1), Pick(2), Pick(3), Pick(4)];
    private static readonly Card[] MoreCards = [Hoe(1), Hoe(2), Hoe(3), Hoe(4), Hoe(5), Hoe(6)];

    [Fact]
    public void AHoneyCakeMakesATreasureWorthMore()
    {
        Duel duel = Start([Cake, Cake, Shovel(6), Shovel(1)], [Pick(1), Heap, Heap, Pick(4)], MoreCards);

        PlayOutcome outcome = Play(duel, card: 0, hole: 0);

        Assert.Equal(new HoleChange(HoleChangeKind.Sweetens, 0, 7, 5), outcome.Holes[0]);
        Assert.False(outcome.PlaysOnceMore);
        Play(duel, card: 4, hole: 3);
        Play(duel, card: 1, hole: 0);
        Play(duel, card: 7, hole: 3);
        Play(duel, duel.GetHand(Side.Far)[0], hole: 3);
        Play(duel, card: 2, hole: 0);
        Assert.Equal(8, duel.GetHole(0).Worth);
    }

    [Fact]
    public void TheHoneyOfACakeGoesToWhoeverGetsTheTreasure()
    {
        Treasure[] treasures = [new("A", 1, 2), new("B", 8, 2), new("C", 8, 2), new("D", 8, 2)];
        Duel duel = Start([Cake, Cake, Cake, Cake], Picks, treasures: treasures);
        Play(duel, card: 0, hole: 0);

        Play(duel, card: 4, hole: 0);

        Assert.Equal(5, duel.GetHoney(Side.Far));
    }

    [Fact]
    public void BeesCloseAHoleForTheNextTurnOfTheOther()
    {
        Duel duel = Start([Bees, Shovel(1), Shovel(2), Shovel(3)], [Pick(1), Hammer, Pick(3), Pick(4)], MoreCards);

        Assert.Equal(HoleChangeKind.Closes, Play(duel, card: 0, hole: 0).Holes[0].Kind);

        Assert.False(duel.IsOpen(0));
        Assert.Equal(Refusal.ClosedByBees, DuelRules.Check(duel, new DuelCommand(4, 0)));
        Assert.DoesNotContain(ListCommands(duel), command => command.Hole == 0);
        Play(duel, card: 4, hole: 1);
        Assert.True(duel.IsOpen(0));
        Play(duel, card: 1, hole: 0);
        Assert.True(duel.IsOpen(0));
    }

    [Fact]
    public void BeesKeepTheHoleClosedForAllCardsOfATurn()
    {
        Duel duel = Start([Bees, Shovel(1), Shovel(2), Shovel(3)], [Spectacles, Pick(2), Pick(3), Pick(4)], MoreCards);
        Play(duel, card: 0, hole: 0);

        Play(duel, card: 4, Duel.EveryHole);

        Assert.True(duel.MustPlayOnceMore);
        Assert.False(duel.IsOpen(0));
    }

    [Fact]
    public void ATurnIsSkippedWhenBeesCloseTheOnlyHole()
    {
        Treasure[] treasures = [new("A", 1, 2), new("B", 1, 2), new("C", 1, 2), new("D", 9, 2)];
        Duel duel = Start([Shovel(1), Shovel(1), Bees, Shovel(3)], Picks, MoreCards, treasures);
        Play(duel, card: 0, hole: 0);
        Play(duel, card: 4, hole: 1);
        Play(duel, card: 1, hole: 2);
        Play(duel, card: 5, hole: 3);

        Play(duel, card: 2, hole: 3);

        Assert.Equal(Side.Near, duel.Turn);
        Assert.Equal(1, duel.SkippedTurns);
        Assert.True(duel.IsOpen(3));
        Play(duel, card: 3, hole: 3);
        Assert.Equal(Side.Far, duel.Turn);
        Assert.Equal(0, duel.SkippedTurns);
    }

    [Fact]
    public void ATurnIsSkippedWhenNoCardIsLeft()
    {
        Duel duel = Start([Shovel(1), Shovel(1), Shovel(1), Hoe(1)], Picks);
        Play(duel, card: 0, hole: 3);
        Play(duel, card: 4, hole: 2);
        Play(duel, card: 1, hole: 3);
        Play(duel, card: 2, hole: 3);
        Play(duel, card: 3, hole: 0);
        Play(duel, card: 5, hole: 1);

        Assert.Equal(Side.Far, duel.Turn);
        Assert.Equal(1, duel.SkippedTurns);
        Assert.False(duel.IsOver);
    }

    [Fact]
    public void TheHammerDigsInAllHolesAtOnce()
    {
        Treasure[] treasures = [new("A", 2, 2), new("B", 1, 3), new("C", 9, 4), new("D", 9, 5), new("E", 9, 6)];
        Duel duel = Start([Hammer, Shovel(1), Shovel(2), Shovel(3)], Picks, MoreCards, treasures);

        PlayOutcome outcome = Play(duel, card: 0, Duel.EveryHole);

        Assert.Equal(HoleChangeKind.Takes, outcome.Holes[0].Kind);
        Assert.Equal(HoleChangeKind.CavesIn, outcome.Holes[1].Kind);
        Assert.Equal(new HoleChange(HoleChangeKind.Digs, 2, 9, 4), outcome.Holes[2]);
        Assert.False(outcome.PlaysOnceMore);
        Assert.Equal(2, duel.GetHoney(Side.Near));
        Assert.Equal(3, duel.GetHoney(Side.Far));

        // Only one treasure was left, so it comes to the first of the two empty places.
        Assert.Equal(4, duel.GetHole(0).Treasure);
        Assert.False(duel.GetHole(1).HasTreasure);
        Assert.Equal(Tool.None, duel.GetHole(2).LastTool);
    }

    [Fact]
    public void TheHammerLeavesAHoleWithBeesAlone()
    {
        Duel duel = Start([Bees, Shovel(1), Shovel(2), Shovel(3)], [Hammer, Pick(2), Pick(3), Pick(4)], MoreCards);
        Play(duel, card: 0, hole: 0);

        PlayOutcome outcome = Play(duel, card: 4, Duel.EveryHole);

        Assert.Equal(HoleChangeKind.None, outcome.Holes[0].Kind);
        Assert.Equal(0, duel.GetHole(0).Dug);
        Assert.Equal(2, duel.GetHole(1).Dug);
    }

    [Fact]
    public void SpectaclesShowTheOtherHandUntilTheTurnIsOver()
    {
        Duel duel = Start([Spectacles, Shovel(1), Shovel(2), Shovel(3)], Picks, MoreCards);
        SideView near = new(duel.Setup, Side.Near);
        SideView far = new(duel.Setup, Side.Far);

        PlayOutcome outcome = Play(duel, card: 0, Duel.EveryHole);
        near.Update(duel);
        far.Update(duel);

        Assert.True(outcome.PlaysOnceMore);
        Assert.Equal([4, 5, 6, 7], near.GetOtherHand().ToArray());
        Assert.Empty(far.GetOtherHand().ToArray());
        Play(duel, card: 1, hole: 0);
        near.Update(duel);
        Assert.False(near.IsOtherHandSeen);
        Assert.Empty(near.GetOtherHand().ToArray());
    }

    [Fact]
    public void SpectaclesAsTheLastCardEndTheTurn()
    {
        Duel duel = Start([Shovel(1), Shovel(1), Shovel(1), Spectacles], Picks);
        Play(duel, card: 0, hole: 3);
        Play(duel, card: 4, hole: 2);
        Play(duel, card: 1, hole: 3);
        Play(duel, card: 2, hole: 3);

        PlayOutcome outcome = Play(duel, card: 3, Duel.EveryHole);

        Assert.False(outcome.PlaysOnceMore);
        Assert.Equal(Side.Far, duel.Turn);
        Assert.False(duel.IsOtherHandSeen);
    }

    [Fact]
    public void TheClawDigsAsDeepAsOneChooses()
    {
        Duel duel = Start([Claw, Shovel(1), Shovel(2), Shovel(3)], Picks, MoreCards);
        int[] depths = [.. ListCommands(duel).Where(command => command is { Card: 0, Hole: 0 }).Select(command => command.Digs)];
        Assert.Equal([1, 2, 3, 4, 5, 6], depths);

        PlayOutcome outcome = Play(duel, card: 0, hole: 1, digs: 5);

        Assert.Equal(5, outcome.Holes[1].Dug);
        Assert.Equal(Tool.None, duel.GetHole(1).LastTool);
        Assert.False(outcome.PlaysOnceMore);
    }

    [Theory]
    [InlineData((int)CardKind.Digging, 2, 0)]
    [InlineData((int)CardKind.Claw, 2, 4)]
    [InlineData((int)CardKind.Hammer, Duel.EveryHole, 0)]
    [InlineData((int)CardKind.Spectacles, Duel.EveryHole, 0)]
    public void PuttingACardIntoAHoleMakesTheRightCommand(int kind, int expectedHole, int expectedDigs)
    {
        Card card = new((CardKind)kind, 1, Tool.None);
        DuelSetup setup = new([card], [], Numbers, HandSize);

        Assert.Equal(new DuelCommand(0, expectedHole, expectedDigs), DuelRules.CreateCommand(setup, 0, hole: 2, digs: 4));
    }
}
