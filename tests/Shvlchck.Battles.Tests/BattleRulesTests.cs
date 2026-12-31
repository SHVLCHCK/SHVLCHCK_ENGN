// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles.Tests;

/// <summary>Each rule on a small drawing.</summary>
public sealed class BattleRulesTests
{
    [Fact]
    public void SomebodyGoesOnceAndThenActsOnce()
    {
        Battle battle = TestBattle.Draw("S...r\n.....");
        int smith = battle.Find("smith").Number;
        Assert.Equal(BattleRefusal.TargetIsNotBeside, battle.CheckAct("smith", "hammer", "rat"));
        Assert.Equal(BattleRefusal.OutOfReach, battle.CheckGo("smith", 3, 0));

        battle.Do(BattleCommand.Go(smith, new GridPlace(3, 1)));
        Assert.Equal(BattleRefusal.HasGone, battle.CheckGo("smith", 2, 1));
        battle.Do(BattleCommand.TakeBack(smith));
        Assert.Equal(new GridPlace(0, 1), battle.Find("smith").Area.Place);
        Assert.Equal(BattleRefusal.HasNotGone, battle.Check(BattleCommand.TakeBack(smith)));

        battle.Do(BattleCommand.Go(smith, new GridPlace(3, 1)));
        BattleForecast forecast = battle.Foresee(BattleCommand.Act(smith, "hammer", battle.Find("rat").Number));
        Assert.True(Assert.Single(forecast.Effects).IsOut);
        IReadOnlyList<BattleEvent> events = battle.Act("smith", "hammer", "rat");
        Assert.Equal(
            [BattleEventKind.Acted, BattleEventKind.LostHealth, BattleEventKind.WentOut, BattleEventKind.Ended],
            events.Select(happened => happened.Kind));
        Assert.Equal(BattleEnd.EnemiesAreOut, battle.End);
        Assert.Equal(BattleSide.Heroes, battle.Winner);
        Assert.Equal(BattleRefusal.BattleIsOver, battle.Check(BattleCommand.EndTurn()));
    }

    [Fact]
    public void WhoeverRunsCanDoNothingElse()
    {
        Battle battle = TestBattle.Draw("C.....r");
        List<BattlePlace> places = [];
        battle.ListPlaces(battle.Find("cook").Number, places);
        Assert.Equal([false, false, false, false, true], places.Select(place => place.IsRun));

        battle.Do(BattleCommand.Go(battle.Find("cook").Number, new GridPlace(5, 0)));
        Assert.Equal(BattleRefusal.HasRun, battle.CheckAct("cook", "pan", "rat"));
        Assert.Equal(BattleSide.Heroes, battle.Turn);
    }

    [Fact]
    public void FriendsCanBePassedAndOthersNot()
    {
        Battle battle = TestBattle.Draw("CSr..");
        Assert.Equal(BattleRefusal.OutOfReach, battle.CheckGo("cook", 3, 0));
        Assert.Equal(BattleRefusal.PlaceIsTaken, battle.CheckGo("cook", 1, 0));
        Assert.Equal(BattleRefusal.None, TestBattle.Draw("CS..r").CheckGo("cook", 2, 0));
    }

    [Theory]
    [InlineData("Sb...", 2, 1, 2)]
    [InlineData("Sb#", 3, 0, 1)]
    [InlineData("Sbr", 3, 0, 1)]
    [InlineData("Sb", 3, 0, 1)]
    public void APushGoesAsFarAsThereIsRoom(string drawing, int healthLost, int tilesPushed, int column)
    {
        Battle battle = TestBattle.Draw(drawing);
        battle.Act("smith", "hammer", "boar");
        Assert.Equal(4 - healthLost, battle.Find("boar").Health);
        Assert.Equal(new GridPlace(column, 0), battle.Find("boar").Area.Place);
        Assert.Equal(tilesPushed, column - 1);
    }

    [Fact]
    public void ALongPushEndsAtTheWallAndHurts()
    {
        // The giant stands on the four tiles in the lower left corner.
        Battle battle = TestBattle.Draw("....#\nG.b..");
        battle.Do(BattleCommand.Act(battle.Find("giant").Number, "kick", battle.Find("boar").Number));
        Assert.Equal(new GridPlace(4, 0), battle.Find("boar").Area.Place);
        Assert.Equal(4 - 1 - 2, battle.Find("boar").Health);
    }

    [Fact]
    public void AThrowNeedsAFreeLineAndEnoughReach()
    {
        Assert.Equal(BattleRefusal.None, TestBattle.Draw("A~.~r").CheckAct("archer", "bow", "rat"));
        Assert.Equal(BattleRefusal.SomethingIsInTheWay, TestBattle.Draw("A.#.r").CheckAct("archer", "bow", "rat"));
        Assert.Equal(BattleRefusal.TargetIsTooFar, TestBattle.Draw("A....r").CheckAct("archer", "bow", "rat"));
    }

    [Fact]
    public void AChargeRunsUpToItsTargetOrAgainstAWall()
    {
        Battle battle = TestBattle.Draw("B..r..");
        IReadOnlyList<BattleEvent> events = battle.Act("boar", "tusks", "rat");
        Assert.Contains(events, happened => happened.Kind == BattleEventKind.Charged && happened.To == new GridPlace(2, 0));

        battle = TestBattle.Draw("B.#.r");
        battle.Act("boar", "tusks", "rat");
        Assert.Equal(new GridPlace(1, 0), battle.Find("boar").Area.Place);
        Assert.Equal(2, battle.Find("rat").Health);

        // The rat did nothing yet. The boar misses its next turn, so the rat has two in a row.
        Assert.Equal(BattleSide.Enemies, battle.Turn);
        battle.Do(BattleCommand.EndTurn());
        Assert.Equal(BattleSide.Enemies, battle.Turn);
        Assert.Equal(2, battle.Round);
        battle.Do(BattleCommand.EndTurn());
        Assert.Equal(BattleSide.Heroes, battle.Turn);

        Assert.Equal(BattleRefusal.SomethingIsInTheWay, TestBattle.Draw("B.S.r").CheckAct("boar", "tusks", "rat"));
        Assert.Equal(BattleRefusal.TargetIsNotStraightAhead, TestBattle.Draw("B..\n..r").CheckAct("boar", "tusks", "rat"));

        // The giant's roll does not say what happens at a wall.
        Assert.Equal(BattleRefusal.SomethingIsInTheWay, TestBattle.Draw(".....\nG.#.r").CheckAct("giant", "roll", "rat"));
    }

    [Fact]
    public void AnotherOneBesideTheTargetMakesABiteWorse()
    {
        Battle battle = TestBattle.Draw("RSR\n.r.");
        Assert.Equal(BattleRefusal.TargetIsFriend, battle.CheckAct("rat", "bite", "smith"));
        Assert.Equal(1, GetHealthLostBy(TestBattle.Draw("rS."), "rat", "bite", "smith"));
        Assert.Equal(2, GetHealthLostBy(TestBattle.Draw("rSr"), "rat", "bite", "smith"));
        Assert.Equal(1, GetHealthLostBy(TestBattle.Draw("rSb"), "rat", "bite", "smith"));
    }

    [Fact]
    public void ConditionsLastForTheTurnsTheySay()
    {
        Battle battle = TestBattle.Draw("Cb....\n......", TestBattle.DriveOff);
        battle.Act("cook", "pan", "boar");

        // The boar is alone, so its turn passed at once, and with it the daze.
        Assert.Equal(2, battle.Round);
        Assert.Empty(battle.Find("boar").Conditions);
        Assert.Equal(1, battle.Find("cook").GetUsesLeft("pan"));

        battle = TestBattle.Draw("Ab....\n......\n.....r");
        battle.Act("archer", "bow", "boar");
        Assert.Equal(1, battle.Find("boar").Steps);
        battle.Do(BattleCommand.EndTurn());
        Assert.Equal(3, battle.Find("boar").Steps);
    }

    [Fact]
    public void WhatFriendsGiveCountsFromTheNextTimeTheyCanUseIt()
    {
        // The smith can still act, so this turn counts.
        Battle battle = TestBattle.Draw("CSb...");
        battle.Act("cook", "cheer", "smith");
        Assert.Equal(1, Assert.Single(battle.Find("smith").Conditions).TurnsLeft);
        battle.Act("smith", "hammer", "boar");
        Assert.Equal(1, battle.Find("boar").Health);
        Assert.Empty(battle.Find("smith").Conditions);

        // The smith is finished, so the next turn counts.
        battle = TestBattle.Draw("CS..r.");
        battle.Do(BattleCommand.Finish(battle.Find("smith").Number));
        battle.Act("cook", "cheer", "smith");
        Assert.Equal(1, Assert.Single(battle.Find("smith").Conditions).TurnsLeft);
        Assert.Equal(BattleSide.Enemies, battle.Turn);
    }

    [Fact]
    public void WhoeverGuardsIsSafeInTheTurnOfTheOthers()
    {
        Battle battle = TestBattle.Draw("rS.");
        battle.Act("smith", "guard", "smith");
        battle.Act("rat", "bite", "smith");
        Assert.Equal(6, battle.Find("smith").Health);
        battle.Do(BattleCommand.EndTurn());
        battle.Act("rat", "bite", "smith");
        Assert.Equal(5, battle.Find("smith").Health);
    }

    [Fact]
    public void WhatWouldChangeNothingIsRefused()
    {
        Battle battle = TestBattle.Draw("CS.r");
        Assert.Equal(BattleRefusal.TargetNeedsNothing, battle.CheckAct("cook", "cake", "smith"));
        Assert.Equal(BattleRefusal.TargetIsSelf, battle.CheckAct("cook", "cake", "cook"));
        Assert.Equal(BattleRefusal.TargetIsNoFriend, battle.CheckAct("cook", "cake", "rat"));
        Assert.Equal(BattleRefusal.TargetIsNotSelf, battle.CheckAct("smith", "guard", "cook"));
        Assert.Equal(BattleRefusal.DoesNotHaveAction, battle.CheckAct("smith", "cake", "cook"));
        Assert.Equal(BattleRefusal.NotTheirTurn, battle.CheckAct("rat", "bite", "smith"));
        Assert.Equal(BattleRefusal.NobodyThere, battle.Check(BattleCommand.Finish(9)));
        InvalidOperationException problem = Assert.Throws<InvalidOperationException>(() => battle.Act("cook", "cake", "smith"));
        Assert.Contains("TargetNeedsNothing", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhoeverComesLaterWaitsUntilThereIsRoom()
    {
        BattleArrival rat = new() { Round = 2, Mark = "north", Fighter = "rat" };
        Battle battle = TestBattle.Draw("S1.b", TestBattle.DriveOff, rat, rat);
        Assert.False(battle.Find("rat").IsHere);
        battle.Do(BattleCommand.EndTurn());
        IReadOnlyList<BattleEvent> events = battle.Do(BattleCommand.EndTurn());
        BattleEvent arrival = Assert.Single(events, happened => happened.Kind == BattleEventKind.Arrived);
        Assert.Equal(new GridPlace(1, 0), arrival.To);
        Assert.Equal([true, false], battle.Fighters.Where(fighter => fighter.Name == "rat").Select(fighter => fighter.IsHere));

        battle.Do(BattleCommand.EndTurn());
        battle.Do(BattleCommand.Go(arrival.Fighter, new GridPlace(2, 0)));
        battle.Do(BattleCommand.EndTurn());
        Assert.All(battle.Fighters, fighter => Assert.True(fighter.IsHere));
    }

    [Theory]
    [InlineData(AimKind.DriveOff, BattleEnd.RoundsRanOut)]
    [InlineData(AimKind.HoldOut, BattleEnd.HeldOut)]
    [InlineData(AimKind.KeepSafe, BattleEnd.HeldOut)]
    public void EveryAimEndsAfterTheLastRound(AimKind kind, BattleEnd end)
    {
        Battle battle = TestBattle.Draw("S...r", new BattleAim { Kind = kind, LastRound = 2, Fighter = kind == AimKind.KeepSafe ? "smith" : null });

        for (int turn = 0; turn < 4; turn++)
        {
            Assert.Equal(BattleEnd.None, battle.End);
            battle.Do(BattleCommand.EndTurn());
        }

        Assert.Equal(end, battle.End);
        Assert.Equal(2, battle.Round);
    }

    [Fact]
    public void ABattleIsLostWithWhoeverHasToBeKeptSafe()
    {
        BattleAim aim = new() { Kind = AimKind.KeepSafe, LastRound = 9, Fighter = "rat" };
        Battle battle = TestBattle.Draw("Rs.S", aim);
        battle.Do(BattleCommand.EndTurn());
        battle.Do(BattleCommand.Act(battle.Fighters.First(fighter => fighter.Side == BattleSide.Enemies).Number, "hammer", battle.Find("rat").Number));
        Assert.Equal(BattleEnd.ProtectedIsOut, battle.End);
        Assert.Equal(BattleSide.Enemies, battle.Winner);
    }

    private static int GetHealthLostBy(Battle battle, string fighter, string action, string target)
    {
        battle.Do(BattleCommand.EndTurn());
        BattleForecast forecast = battle.Foresee(BattleCommand.Act(battle.Find(fighter).Number, action, battle.Find(target).Number));
        BattleEffect effect = Assert.Single(forecast.Effects);
        return effect.HealthBefore - effect.HealthAfter;
    }
}
