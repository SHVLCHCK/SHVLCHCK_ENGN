// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Commanding;

/// <summary>Digging, helping, uncovering, danger and what a side does not see, all as the player does them.</summary>
public sealed class CommanderSpecialTests
{
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;

    private static readonly CommanderInput Special = new() { IsSpecialPressed = true };
    private static readonly CommanderInput Back = new() { IsBackPressed = true };
    private static readonly CommanderInput Danger = new() { IsDangerPressed = true };

    [Fact]
    public void DiggingTakesOnePressForEachOfTheTwoTiles()
    {
        Commander commander = Start(Create(".A..b", Digger("A"), Somebody("b")));
        Press(commander, 1);
        commander.Step(Special);
        Assert.True(commander.IsUsingSpecial);
        Assert.Equal([new(0, 0), new(2, 0)], commander.SpecialTiles.OrderBy(tile => tile.Column));

        Press(commander, 2);
        Assert.Equal(new GridPlace(2, 0), commander.TileToDigUp);
        Assert.Equal([new(0, 0)], commander.SpecialTiles);
        Point(commander, 0);
        Assert.Equal((OfferKind.Dig, new DigResult(Earth.Ditch, Earth.Heap, ClosesHole: false)), (commander.Offer.Kind, commander.Offer.Digging));

        Press(commander, 0);

        Assert.Equal(BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(0, 0)), Assert.Single(commander.Done).Command);
        Assert.Equal((Battle.Nobody, false), (commander.Chosen, commander.IsUsingSpecial));
    }

    [Fact]
    public void GoingBackLeavesTheSpecialStepByStep()
    {
        Commander commander = Start(Create(".A..b", Digger("A"), Somebody("b")));
        Press(commander, 1);
        commander.Step(Special);
        Press(commander, 2);

        commander.Step(Back);
        Assert.Equal((null, true), (commander.TileToDigUp, commander.IsUsingSpecial));

        commander.Step(Back);
        Assert.Equal((false, First), (commander.IsUsingSpecial, commander.Chosen));

        commander.Step(Back);
        Assert.Equal(Battle.Nobody, commander.Chosen);
    }

    [Fact]
    public void APressBesideEverythingLeavesOnlyOneThing()
    {
        Commander commander = Start(Create(".A...b", Digger("A"), Somebody("b")));
        Press(commander, 1);
        commander.Step(Special);
        Press(commander, 2);

        Press(commander, 4);
        Assert.Equal((null, true), (commander.TileToDigUp, commander.IsUsingSpecial));

        Press(commander, 4);
        Assert.Equal((false, First), (commander.IsUsingSpecial, commander.Chosen));
    }

    [Fact]
    public void TheSpecialKeyDoesNothingForWhoeverHasNone()
    {
        Commander commander = Start(Create("A..b", Somebody("A"), Somebody("b")));
        Press(commander, 0);

        commander.Step(Special);

        Assert.Equal((false, Refusal.CannotDoThat), (commander.IsUsingSpecial, commander.CheckSpecial()));
    }

    [Fact]
    public void ACakeAndAWhistleNeedASecondPress()
    {
        Battle battle = Create("ABC.d", Feeder("A"), Somebody("B"), Whistler("C"), Somebody("d"));
        battle.TakeHearts(Second, 3);
        Commander commander = Start(battle);
        Press(commander, 0);
        commander.Step(Special);

        Press(commander, 1);
        Assert.Equal((OfferKind.Feed, 2), (commander.Proposal?.Kind, commander.Proposal?.HeartsBack));
        Press(commander, 1);
        Assert.Equal(4, battle.GetPiece(Second).Hearts);

        // Whoever is whistled for is chosen at once, so that the player can go on with them.
        Press(commander, 2);
        commander.Step(Special);
        Press(commander, 0);
        Press(commander, 0);
        Assert.Equal((First, false), (commander.Chosen, battle.GetPiece(First).IsFinished));
        Assert.True(battle.GetPiece(Third).IsFinished);
    }

    [Fact]
    public void SomebodyWithOnlyASpecialLeftIsStillIdle()
    {
        Commander commander = Start(Create(".A...b", Digger("A"), Somebody("b")));
        Press(commander, 1);
        Press(commander, 2);

        Assert.Equal(1, commander.CountIdle());
    }

    [Fact]
    public void AWayThatUncoversSomethingNeedsASecondPress()
    {
        Commander commander = Start(CreateHidden("A.......b", Somebody("A", sight: 4), Somebody("b")));
        Press(commander, 0);

        Press(commander, 2);
        Assert.Equal((OfferKind.Go, true), (commander.Proposal?.Kind, commander.Proposal?.IsUncovering));
        Press(commander, 2);

        Assert.Equal(new GridPlace(2, 0), commander.Battle.GetPiece(First).Place);
        Assert.False(commander.CanTakeBack);
    }

    [Fact]
    public void AHiddenOneIsNotOfferedAndAHiddenTileOffersNothing()
    {
        Commander commander = Start(CreateHidden("A...b", Somebody("A", sight: 2), Somebody("b")));

        Point(commander, 4);
        Assert.Equal(OfferKind.Nothing, commander.Offer.Kind);

        Press(commander, 0);
        Assert.Empty(commander.Targets);
        Point(commander, 4);
        Assert.Equal(OfferKind.Nothing, commander.Offer.Kind);
    }

    [Fact]
    public void AChargeThatADitchStopsIsOfferedOnlyWhenNothingElseHits()
    {
        Commander stopped = Start(Create("A.-.b", Charger("A") with { Steps = 0 }, Somebody("b")));
        Press(stopped, 0);
        Point(stopped, 4);
        Assert.Equal((OfferKind.Strike, ChargeStop.Ditch), (stopped.Offer.Kind, stopped.Offer.Blow.StoppedBy));

        Commander around = Start(Create(
            """
            .....
            A.-.b
            """,
            Charger("A") with { Steps = 5 },
            Somebody("b")));
        Press(around, 0);
        Point(around, 4);
        Assert.Equal(ChargeStop.Nothing, around.Offer.Blow.StoppedBy);
        Assert.NotEqual(new GridPlace(0, 0), around.Offer.Place);
    }

    [Fact]
    public void TheDangerFromAllOthersIsSwitchedOnAndOff()
    {
        Commander commander = Start(Create("A....b", Somebody("A"), Somebody("b", steps: 1)));
        Assert.False(commander.IsInDanger(new GridPlace(4, 0)));

        commander.Step(Danger);
        Assert.Equal((true, true, false), (commander.IsDangerShown, commander.IsInDanger(new GridPlace(3, 0)), commander.IsInDanger(new GridPlace(2, 0))));

        commander.Step(Danger);
        Assert.False(commander.IsInDanger(new GridPlace(3, 0)));
    }

    [Fact]
    public void ChoosingOneOfTheOthersShowsOnlyTheirDanger()
    {
        Commander commander = Start(Create("b.....c..A", Somebody("A"), Somebody("b", steps: 1), Somebody("c", steps: 1)));

        Press(commander, 0);
        Assert.Equal((Second, true, false), (commander.Watched, commander.IsInDanger(new GridPlace(1, 0)), commander.IsInDanger(new GridPlace(5, 0))));

        // Another press on them ends it, and so does going back.
        Press(commander, 0);
        Assert.Equal(Battle.Nobody, commander.Watched);
        Press(commander, 6);
        commander.Step(Back);
        Assert.Equal((Battle.Nobody, false), (commander.Watched, commander.IsInDanger(new GridPlace(5, 0))));
    }

    [Fact]
    public void TheDangerFollowsTheBattle()
    {
        Commander commander = Start(Create("A.b..C", Somebody("A", pushes: true), Somebody("b", steps: 0), Somebody("C")));
        commander.Step(Danger);
        Press(commander, 0);

        Press(commander, 2);
        Press(commander, 2);

        Assert.Equal((false, true), (commander.IsInDanger(new GridPlace(1, 0)), commander.IsInDanger(new GridPlace(4, 0))));
    }

    [Fact]
    public void AfterTheTurnTheOtherSideSeesOnlyWhatItKnows()
    {
        Commander commander = Start(CreateHidden("A.......b", Somebody("A", sight: 2), Somebody("b", sight: 3)));
        Assert.Null(commander.View.FindPiece(Second));

        commander.Step(new CommanderInput { IsEndTurnPressed = true });
        commander.Step(new CommanderInput { IsEndTurnPressed = true });

        Assert.Equal((Side.Raiders, false, true), (commander.View.Side, commander.View.FindPiece(First) is not null, commander.View.FindPiece(Second) is not null));
    }

    private static Commander Start(Battle battle)
    {
        return new Commander(battle, new Confirming { Going = false, Uncovering = true, Striking = true, Helping = true, EndOfTurn = true });
    }

    private static void Point(Commander commander, int column)
    {
        commander.Step(new CommanderInput { Tile = new GridPlace(column, 0) });
    }

    private static void Press(Commander commander, int column)
    {
        commander.Step(new CommanderInput { Tile = new GridPlace(column, 0), IsChoosePressed = true });
    }
}
