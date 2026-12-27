// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>How the people and animals of "Who can do what" in Engine-Design.md strike: thrown, charged and together.</summary>
public sealed class BlowWayTests
{
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;

    [Theory]
    [InlineData("Ab....", nameof(Refusal.None))]
    [InlineData("A..b..", nameof(Refusal.None))]
    [InlineData("A...b.", nameof(Refusal.TargetIsTooFar))]
    [InlineData("A#.b..", nameof(Refusal.SomethingIsInTheWay))]
    [InlineData("A^.b..", nameof(Refusal.SomethingIsInTheWay))]
    [InlineData("A-.b..", nameof(Refusal.None))]
    [InlineData("A~.b..", nameof(Refusal.None))]
    [InlineData("AC.b..", nameof(Refusal.None))]
    public void AThrowReachesThreeTilesAndNothingThatHidesMayBeInBetween(string drawing, string refusal)
    {
        PieceKind[] kinds = drawing.Contains('C', StringComparison.Ordinal)
            ? [Thrower("A"), Somebody("b"), Somebody("C")]
            : [Thrower("A"), Somebody("b")];

        Assert.Equal(refusal, Check(Create(drawing, kinds), BattleCommand.Strike(First, Second)).ToString());
    }

    [Fact]
    public void WhoeverIsStungHasFewerStepsInTheirNextTurnOnly()
    {
        Battle battle = Create("A..b....", Thrower("A", stepsTaken: 2), Somebody("b", steps: 5));
        Assert.Equal(2, Blows.Foresee(battle, First, new GridPlace(0, 0), Second).StepsTaken);

        Do(battle, BattleCommand.Strike(First, Second));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Go(Second, new GridPlace(6, 0))));
        Assert.Equal(Refusal.OutOfReach, Check(battle, BattleCommand.Go(Second, new GridPlace(7, 0))));

        EndTurn(EndTurn(battle));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Go(Second, new GridPlace(7, 0))));
    }

    [Fact]
    public void AnotherOneOfTheSameKindBesideMakesTheBiteWorse()
    {
        PieceKind rat = Somebody("a", strikes: 1);
        rat = rat with { Blow = rat.Blow with { MoreHeartsTogether = 1 } };
        Battle alone = EndTurn(Create("aB.b", rat, Somebody("B"), rat with { Key = "b" }));
        BattleSetup setup = alone.Setup;
        Battle together = EndTurn(new Battle(setup with
        {
            Pieces = [setup.Pieces[0], setup.Pieces[1], new BattlePiece("Rat", rat, Side.Raiders, new GridPlace(2, 0))],
        }));

        Assert.Equal(new BlowResult { HeartsFromBlow = 1 }, Blows.Foresee(alone, First, new GridPlace(0, 0), Second));
        Assert.Equal(new BlowResult { HeartsFromBlow = 1, HeartsTogether = 1 }, Blows.Foresee(together, First, new GridPlace(0, 0), Second));
    }

    [Fact]
    public void AChargeRunsUpToTheOtherAndPushes()
    {
        Battle battle = Create("A....b.", Charger("A"), Somebody("b"));
        BlowResult foreseen = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);
        Assert.Equal(new BlowResult { HeartsFromBlow = 2, StrikerGoesTo = new GridPlace(4, 0), PushedTo = new GridPlace(6, 0) }, foreseen);

        Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(4, 0), new GridPlace(6, 0)), (battle.GetPiece(First).Place, battle.GetPiece(Second).Place));
        Assert.False(battle.GetPiece(First).IsDazed);
    }

    [Theory]
    [InlineData("A.....b", nameof(Refusal.TargetIsTooFar))]
    [InlineData("A.C.b..", nameof(Refusal.SomethingIsInTheWay))]
    [InlineData("A.c.b..", nameof(Refusal.SomethingIsInTheWay))]
    [InlineData("A.^Cb..", nameof(Refusal.None))]
    public void AChargeGoesFiveTilesAndNotThroughAnybody(string drawing, string refusal)
    {
        PieceKind[] kinds = drawing.Contains('C', StringComparison.OrdinalIgnoreCase)
            ? [Charger("A"), Somebody("b"), Somebody(drawing.Contains('C', StringComparison.Ordinal) ? "C" : "c")]
            : [Charger("A"), Somebody("b")];

        Assert.Equal(refusal, Check(Create(drawing, kinds), BattleCommand.Strike(First, Second)).ToString());
    }

    [Fact]
    public void AChargeGoesOnlyStraightAhead()
    {
        Battle battle = Create("..b\nA..", Charger("A"), Somebody("b"));

        Assert.Equal(Refusal.TargetIsNotStraightAhead, Check(battle, BattleCommand.Strike(First, Second)));
    }

    [Theory]
    [InlineData("A.-.b", nameof(ChargeStop.Ditch), 2, nameof(Earth.Ditch))]
    [InlineData("A.^.b", nameof(ChargeStop.Heap), 1, nameof(Earth.Level))]
    [InlineData("A.~.b", nameof(ChargeStop.Wall), 1, nameof(Earth.Level))]
    [InlineData("A-..b", nameof(ChargeStop.Ditch), 1, nameof(Earth.Level))]
    public void ADitchAHeapOrAWallStopsTheChargeAndDazes(string drawing, string stop, int endsAt, string earthAfterwards)
    {
        Battle battle = Create(drawing, Charger("A"), Somebody("b"));
        BlowResult foreseen = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);
        Assert.Equal(new BlowResult { StrikerGoesTo = new GridPlace(endsAt, 0), StoppedBy = Enum.Parse<ChargeStop>(stop) }, foreseen);

        Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(endsAt, 0), true), (battle.GetPiece(First).Place, battle.GetPiece(First).IsDazed));
        Assert.Equal(5, battle.GetPiece(Second).Hearts);
        Assert.Equal(earthAfterwards, battle.GetEarth(new GridPlace(2, 0)).ToString());
    }

    [Fact]
    public void AHeapRightInFrontStopsTheChargeWithoutAStep()
    {
        Battle battle = Create("A^.b", Charger("A"), Somebody("b"));

        Assert.Equal(new BlowResult { StoppedBy = ChargeStop.Heap }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));
        Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(0, 0), Earth.Level), (battle.GetPiece(First).Place, battle.GetEarth(new GridPlace(1, 0))));
    }

    [Fact]
    public void WhoeverIsDazedMissesATurnAndLosesMoreHearts()
    {
        Battle battle = Create("A.^.bC", Charger("A"), Somebody("b", strikes: 1), Somebody("C"));
        Do(battle, BattleCommand.Strike(First, Second));
        EndTurn(battle);
        Assert.Equal(Side.Raiders, battle.Turn);
        BlowResult blow = Blows.Foresee(battle, Second, new GridPlace(2, 0), First);
        Assert.Equal(new BlowResult { HeartsFromBlow = 1, HeartsFromDaze = 1 }, blow);

        EndTurn(battle);
        Assert.Equal(Refusal.IsDazed, Check(battle, BattleCommand.Finish(First)));

        EndTurn(EndTurn(battle));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Finish(First)));
        Assert.False(battle.GetPiece(First).IsDazed);
    }

    [Fact]
    public void ASideOnWhichEverybodyIsDazedMissesItsTurnAtOnce()
    {
        Battle battle = EndTurn(Create("a.^.B", Charger("a"), Somebody("B")));

        Do(battle, BattleCommand.Strike(First, Second));
        EndTurn(battle);

        Assert.Equal((Side.Villagers, 3), (battle.Turn, battle.Round));
    }

    [Fact]
    public void NobodyChargesOutOfADitchButTheyStrikeWhoeverIsBeside()
    {
        Battle far = Create(".A.b", Charger("A"), Somebody("b"));
        far.SetEarth(new GridPlace(1, 0), Earth.Ditch);
        Battle beside = Create(".Ab.", Charger("A"), Somebody("b"));
        beside.SetEarth(new GridPlace(1, 0), Earth.Ditch);

        Assert.Equal(Refusal.StandsInDitch, Check(far, BattleCommand.Strike(First, Second)));
        Assert.Equal(Refusal.None, Check(beside, BattleCommand.Strike(First, Second)));
    }

    /// <summary>The ditch behind whoever is charged at holds them, and does not stop the charge.</summary>
    [Fact]
    public void AChargeCanPushIntoADitch()
    {
        Battle battle = Create("A..b-", Charger("A"), Somebody("b"));

        BlowResult result = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);

        Assert.Equal((ChargeStop.Nothing, true, new GridPlace(4, 0)), (result.StoppedBy, result.IsHeld, result.PushedTo));
    }

    [Fact]
    public void SomebodyLargeIsStoppedByADitchInFrontOfAnyOfTheirTiles()
    {
        Battle battle = Create(
            """
            ...-..
            A....b
            """,
            Charger("A") with { Size = 2 },
            Somebody("b"));

        BlowResult result = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);

        Assert.Equal((ChargeStop.Ditch, new GridPlace(2, 0)), (result.StoppedBy, result.StrikerGoesTo));
    }

    /// <summary>Somebody large stands on the heap with one half and runs off it.</summary>
    [Fact]
    public void WhatSomebodyLargeStandsOnDoesNotStopThem()
    {
        Battle battle = Create(
            """
            .^....
            A...b.
            """,
            Charger("A") with { Size = 2 },
            Somebody("b"));

        BlowResult result = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);

        Assert.Equal((ChargeStop.Nothing, new GridPlace(2, 0)), (result.StoppedBy, result.StrikerGoesTo));
    }

    [Fact]
    public void NobodyLosesMoreHeartsThanTheyHave()
    {
        PieceKind strong = Somebody("A", pushes: true);
        Battle battle = Create("Ab#C", strong with { Blow = strong.Blow with { MoreHeartsTogether = 4 } }, Somebody("b", hearts: 3), Somebody("C"));

        Assert.Equal(
            new BlowResult { HeartsFromBlow = 2, HeartsFromPush = 1, IsPushedAgainst = true, IsOut = true },
            Blows.Foresee(battle, First, new GridPlace(0, 0), Second));
        Assert.Equal(5, battle.GetPiece(Third).Hearts);
    }

    private static Refusal Check(Battle battle, BattleCommand command)
    {
        return new BattleRules(battle.Setup).Check(battle, command);
    }

    private static void Do(Battle battle, BattleCommand command)
    {
        new BattleRules(battle.Setup).Do(battle, command);
    }

    private static Battle EndTurn(Battle battle)
    {
        Do(battle, BattleCommand.EndTurn);
        return battle;
    }
}
