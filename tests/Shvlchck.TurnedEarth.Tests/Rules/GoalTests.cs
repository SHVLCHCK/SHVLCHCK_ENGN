// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>When a battle with a goal is won and lost.</summary>
public sealed class GoalTests
{
    private const int First = 0;
    private const int Second = 1;

    /// <summary>A raider far from the grain, which is the wall in the middle of the lower row.</summary>
    private const string FarFromGrain =
        """
        .....r
        ......
        H.#..*
        """;

    /// <summary>A raider beside the grain.</summary>
    private const string BesideGrain =
        """
        ......
        ..r...
        H.#..*
        """;

    [Fact]
    public void TheBattleIsLostWhenWhoeverHasToStayIsOut()
    {
        Battle battle = Begin("H.S..r", new BattleGoal(GoalKind.DriveOffRaiders, LastRound: 5) { Protects = "H" }, "HSr");

        battle.Change(Second, battle.GetPiece(Second) with { Hearts = 0 });
        Assert.Equal(BattleEnd.None, battle.End);

        battle.Change(First, battle.GetPiece(First) with { Hearts = 0 });

        Assert.Equal((BattleEnd.ProtectedIsOut, Side.Raiders), (battle.End, battle.Winner!.Value));
    }

    [Fact]
    public void RaidersThatStayAfterTheLastRoundWin()
    {
        Battle battle = Begin("H....r", new BattleGoal(GoalKind.DriveOffRaiders, LastRound: 2), "Hr");

        EndTurns(battle, 3);
        Assert.Null(battle.Winner);
        EndTurns(battle, 1);

        Assert.Equal((BattleEnd.RoundsRanOut, Side.Raiders), (battle.End, battle.Winner!.Value));
    }

    [Fact]
    public void TheVillagersWinWhenNoRaiderIsLeft()
    {
        Battle battle = Begin("H....r", new BattleGoal(GoalKind.DriveOffRaiders, LastRound: 2), "Hr");

        battle.Change(Second, battle.GetPiece(Second) with { Hearts = 0 });

        Assert.Equal((BattleEnd.RaidersDrivenOff, Side.Villagers), (battle.End, battle.Winner!.Value));
    }

    [Fact]
    public void ARaiderThatEndsItsTurnBesideTheGrainTakesASack()
    {
        Battle battle = Begin(BesideGrain, GrainGoal(sacks: 3, lastRound: 10), "Hr");

        EndTurns(battle, 1);
        Assert.Equal(3, battle.GrainLeft);
        EndTurns(battle, 1);

        Assert.Equal(2, battle.GrainLeft);
        Assert.Null(battle.Winner);
    }

    [Fact]
    public void ADazedRaiderTakesNoGrain()
    {
        Battle battle = Begin(BesideGrain, GrainGoal(sacks: 3, lastRound: 10), "Hr");
        EndTurns(battle, 1);
        battle.Change(Second, battle.GetPiece(Second) with { TurnsDazed = 1 });

        Assert.False(battle.TakesGrain(Second));
    }

    [Fact]
    public void TheRaidersWinWhenTheGrainIsGone()
    {
        Battle battle = Begin(BesideGrain, GrainGoal(sacks: 1, lastRound: 10), "Hr");

        EndTurns(battle, 2);

        Assert.Equal((BattleEnd.GrainGone, Side.Raiders), (battle.End, battle.Winner!.Value));
    }

    [Fact]
    public void GrainThatIsStillThereAfterTheLastRoundWins()
    {
        Battle battle = Begin(FarFromGrain, GrainGoal(sacks: 3, lastRound: 2), "Hr");

        EndTurns(battle, 4);

        Assert.Equal((BattleEnd.GrainKept, Side.Villagers), (battle.End, battle.Winner!.Value));
    }

    [Fact]
    public void ClosingEveryHoleWins()
    {
        const string Drawing =
            """
            .....r
            ......
            ...H*.
            """;
        BattleSetup setup = DrawnBattle.CreateSetup(Drawing, DrawnBattle.Digger("H"), DrawnBattle.Somebody("r"));
        Battle battle = DrawnBattle.Begin(Drawing, setup with { Goal = GrainGoal(sacks: 3, lastRound: 10) with { HoleCount = 1 } });

        new BattleRules(battle.Setup).Do(battle, BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(4, 0)));

        Assert.Equal((1, BattleEnd.HolesClosed), (battle.CountClosedHoles(), battle.End));
    }

    [Fact]
    public void WhatASideImaginesAndACopyKnowTheSacks()
    {
        Battle battle = Begin(BesideGrain, GrainGoal(sacks: 3, lastRound: 10), "Hr");
        Battle copy = new(battle.Setup);
        EndTurns(battle, 2);

        Assert.False(copy.IsSameAs(battle));
        copy.CopyFrom(battle);

        Assert.True(copy.IsSameAs(battle));
        Assert.Equal(2, new SideView(battle, Side.Villagers).GrainLeft);
    }

    /// <summary>The wall in the third place of the lowest row holds the grain.</summary>
    private static BattleGoal GrainGoal(int sacks, int lastRound)
    {
        return new BattleGoal(GoalKind.KeepTheGrain, lastRound) { Sacks = sacks, Grain = [new GridPlace(2, 0)] };
    }

    private static Battle Begin(string drawing, BattleGoal goal, string letters)
    {
        PieceKind[] kinds = [.. letters.Select(letter => DrawnBattle.Somebody(letter.ToString()))];
        return DrawnBattle.Begin(drawing, DrawnBattle.CreateSetup(drawing, kinds) with { Goal = goal });
    }

    private static void EndTurns(Battle battle, int count)
    {
        BattleRules rules = new(battle.Setup);

        for (int turn = 0; turn < count; turn++)
        {
            rules.Do(battle, BattleCommand.EndTurn);
        }
    }
}
