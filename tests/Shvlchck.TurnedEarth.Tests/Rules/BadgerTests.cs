// 261227_code
// 261231_documentation
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>"The badger" in the old design document: each of its rules, and the moments in which two of them meet.</summary>
public sealed class BadgerTests
{
    /// <summary>The badger is always the first one of each drawing here.</summary>
    private const int TheBadger = 0;
    private const int First = 1;
    private const int Second = 2;

    private static readonly BadgerStage Calm = new(Hearts: 12, ChargeSteps: 6, BurrowSteps: 8, LeavesCloud: false);
    private static readonly BadgerStage Angry = new(Hearts: 8, ChargeSteps: 8, BurrowSteps: 11, LeavesCloud: false);
    private static readonly BadgerStage Furious = new(Hearts: 4, ChargeSteps: 8, BurrowSteps: 11, LeavesCloud: true);

    [Fact]
    public void ItsThickSkinShrugsOffEveryBlow()
    {
        Battle battle = Create("..A\nb..", Badger(), Somebody("A", pushes: true));

        BlowResult foreseen = Blows.Foresee(battle, First, new GridPlace(2, 1), TheBadger);
        Do(battle, BattleCommand.Strike(First, TheBadger));

        Assert.Equal((true, 0, (GridPlace?)null), (foreseen.IsShruggedOff, foreseen.Hearts, foreseen.PushedTo));
        Assert.Equal((12, new GridPlace(0, 0)), (battle.GetPiece(TheBadger).Hearts, battle.GetPiece(TheBadger).Place));
    }

    [Fact]
    public void WhileItIsStuckEveryBlowCountsButNobodyPushesIt()
    {
        Battle battle = Create("...A.\nb....", Badger(), Somebody("A", pushes: true, strikes: 4));
        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });
        battle.MoveTo(First, new GridPlace(2, 1));

        BlowResult foreseen = Blows.Foresee(battle, First, new GridPlace(2, 1), TheBadger);
        Do(battle, BattleCommand.Strike(First, TheBadger));

        Assert.Equal((false, 4, (GridPlace?)null, 0), (foreseen.IsShruggedOff, foreseen.Hearts, foreseen.PushedTo, foreseen.HeartsFromPush));
        Assert.Equal((8, new GridPlace(0, 0)), (battle.GetPiece(TheBadger).Hearts, battle.GetPiece(TheBadger).Place));
    }

    [Fact]
    public void ItNeverGoesOrStrikesLikeTheOthers()
    {
        Battle battle = CreateForRaiders("..A.\nb...", Badger(), Somebody("A"));

        Assert.Equal(Refusal.CannotDoThat, Check(battle, BattleCommand.Go(TheBadger, new GridPlace(1, 0))));
        Assert.Equal(Refusal.CannotDoThat, Check(battle, BattleCommand.Strike(TheBadger, First)));
        Assert.All(List(battle), command => Assert.True(
            command.Kind is CommandKind.AnnounceCharge or CommandKind.DigIn or CommandKind.Finish or CommandKind.EndTurn));
    }

    [Fact]
    public void ItAnnouncesOneRoundBeforeAndNothingElseIsPossibleUntilItHasDoneIt()
    {
        Battle battle = CreateForRaiders("........\nb......A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 0)));

        Assert.Equal((AnnouncedDeed.Charge, 2, 6), (battle.Announced.Deed, battle.Announced.Round, battle.Announced.Steps));
        Assert.Equal((Side.Villagers, new GridPlace(0, 0)), (battle.Turn, battle.GetPiece(TheBadger).Place));

        Do(battle, BattleCommand.EndTurn);

        Assert.Equal([BattleCommand.CarryOut(TheBadger)], List(battle));
        Assert.Equal(Refusal.BadgerIsFirst, Check(battle, BattleCommand.EndTurn));
        Assert.Equal(Refusal.BadgerIsFirst, Check(battle, BattleCommand.Finish(TheBadger)));

        Do(battle, BattleCommand.CarryOut(TheBadger));

        // Then it can announce again in the same turn.
        Assert.Equal((AnnouncedDeed.None, Side.Raiders), (battle.Announced.Deed, battle.Turn));
        Assert.Contains(List(battle), command => command.Kind == CommandKind.DigIn);
        Assert.Equal(Refusal.NothingIsAnnounced, Check(battle, BattleCommand.CarryOut(TheBadger)));
    }

    [Fact]
    public void ItsRaidersWaitUntilItHasDoneWhatItAnnounced()
    {
        Battle battle = CreateForRaiders("........c\nb......A.", Badger(), Somebody("A"), Somebody("c"));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 0)), BattleCommand.EndTurn, BattleCommand.EndTurn);

        Assert.Equal(Refusal.BadgerIsFirst, Check(battle, BattleCommand.Finish(Second)));
        Do(battle, BattleCommand.CarryOut(TheBadger));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Finish(Second)));
    }

    [Theory]
    [InlineData("..........\nb.........", 6)]
    [InlineData("....#.....\nb.........", 2)]
    [InlineData("..........\nb...~.....", 2)]
    [InlineData("......\nb.....", 4)]
    [InlineData("...^......\nb...^.....", 6)]
    public void AChargeIsAnnouncedAsFarAsAWallAndTheEdgeLetIt(string drawing, int steps)
    {
        Battle battle = CreateForRaiders(drawing + "\nA" + new string('.', drawing.IndexOf('\n') - 1), Badger(), Somebody("A"));

        Assert.Equal(steps, Badgers.FindChargeTo(battle, new GridPlace(steps, 1)).Steps);
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(steps, 1))));

        // It cannot choose to stop earlier.
        Assert.Equal(Refusal.CannotChargeThere, Check(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(steps - 1, 1))));
    }

    [Fact]
    public void ItNeverAnnouncesAnythingThatNobodyCouldStopWithADitch()
    {
        Battle battle = CreateForRaiders("======\nb=====\n=====A", Badger(), Somebody("A"));

        Assert.Equal([BattleCommand.Finish(TheBadger), BattleCommand.EndTurn], List(battle));
    }

    [Fact]
    public void AChargeTakesHeartsFromTheFirstOneAndPushesThemAside()
    {
        Battle battle = Charge("..........\n....A.....\nb.........\n..........\n........C.", 7, Badger(stages: Angry), Somebody("A"), Somebody("C"));

        Assert.Equal((2, new GridPlace(4, 4)), (battle.GetPiece(First).Hearts, battle.GetPiece(First).Place));
        Assert.Equal(new GridPlace(8, 2), battle.GetPiece(TheBadger).Place);
    }

    [Theory]
    [InlineData(".....\n..A..\nb....\n.....", 2, 3)]
    [InlineData("..#..\n..A..\nb....\n.....", 2, 0)]
    [InlineData("..^..\n..A..\nb....\n.....", 2, 0)]
    [InlineData("..#..\n.....\nb.A..\n..#..", 2, 1)]
    public void ItPushesToTheNearerSideFirstAndOnlyWhereSomebodyCanStand(string drawing, int column, int row)
    {
        Battle battle = Charge(drawing, 3, Badger(), Somebody("A"));

        // In the last drawing there is no room at all, so the badger stops in front of them.
        bool isStopped = drawing.StartsWith("..#..\n.....", StringComparison.Ordinal);
        Assert.Equal((2, new GridPlace(column, row)), (battle.GetPiece(First).Hearts, battle.GetPiece(First).Place));
        Assert.Equal(new GridPlace(isStopped ? 0 : 3, 1), battle.GetPiece(TheBadger).Place);
    }

    [Fact]
    public void ItHitsTwoWhoStandSideBySide()
    {
        Battle battle = Charge("......\n...A..\nb..C..\n......", 4, Badger(), Somebody("A"), Somebody("C"));

        Assert.Equal((new GridPlace(3, 3), 2), (battle.GetPiece(First).Place, battle.GetPiece(First).Hearts));
        Assert.Equal((new GridPlace(3, 0), 2), (battle.GetPiece(Second).Place, battle.GetPiece(Second).Hearts));
        Assert.Equal(new GridPlace(4, 1), battle.GetPiece(TheBadger).Place);
    }

    [Fact]
    public void ItStopsBeforeTheSecondOneInItsWay()
    {
        Battle battle = Charge(".......\n..A....\nb...C..\n.......", 5, Badger(), Somebody("A"), Somebody("C"));

        Assert.Equal((2, 5), (battle.GetPiece(First).Hearts, battle.GetPiece(Second).Hearts));
        Assert.Equal(new GridPlace(2, 1), battle.GetPiece(TheBadger).Place);
    }

    [Fact]
    public void AChargeHitsItsOwnRaidersToo()
    {
        Battle battle = Charge("......\n...c..\nb.....\n.....A", 4, Badger(), Somebody("A"), Somebody("c"));

        Assert.Equal((2, new GridPlace(3, 3)), (battle.GetPiece(Second).Hearts, battle.GetPiece(Second).Place));
    }

    [Fact]
    public void WhoeverIsPushedIntoADitchIsHeld()
    {
        Battle battle = Charge("..-...\n..A...\nb.....\n......", 4, Badger(), Somebody("A"));

        // They are held in their next turn, which has begun already or comes next.
        Assert.True(battle.GetPiece(First).IsHeld);
        Assert.Equal(new GridPlace(2, 3), battle.GetPiece(First).Place);
    }

    [Fact]
    public void WhoeverIsOutIsNotPushed()
    {
        Battle battle = Charge("......\n..A...\nb.....\n.....C", 4, Badger(), Somebody("A", hearts: 3), Somebody("C"));

        Assert.True(battle.GetPiece(First).IsOut);
        Assert.Equal(new GridPlace(4, 1), battle.GetPiece(TheBadger).Place);
    }

    [Fact]
    public void HeapsDoNotStopItAndAreLevelAfterwards()
    {
        Battle battle = Charge("...^...\nb...^..\n......A", 5, Badger(), Somebody("A"));

        Assert.Equal(new GridPlace(5, 1), battle.GetPiece(TheBadger).Place);
        Assert.Equal((Earth.Level, Earth.Level), (battle.GetEarth(new GridPlace(3, 2)), battle.GetEarth(new GridPlace(4, 1))));
        Assert.False(battle.GetPiece(TheBadger).IsStuck);
    }

    [Theory]
    [InlineData("...-...\nb......\n......A")]
    [InlineData(".......\nb..-...\n......A")]
    [InlineData("...-...\nb..-...\n......A")]
    [InlineData("...-.-.\nb......\n......A")]
    [InlineData("...-...\nb..^...\n......A")]
    public void ADitchUnderOnlyOneHalfOfItIsEnough(string drawing)
    {
        Battle battle = Charge(drawing, 5, Badger(), Somebody("A"));

        // It stands with its front half on the first ditch.
        Assert.Equal(new GridPlace(2, 1), battle.GetPiece(TheBadger).Place);
        Assert.True(battle.GetPiece(TheBadger).IsStuck);
    }

    [Fact]
    public void SomebodyInFrontOfADitchIsHitBeforeItGetsStuck()
    {
        Battle battle = Charge("...-...\nb..A...\n.......", 5, Badger(), Somebody("A"));

        Assert.Equal((2, new GridPlace(3, 0)), (battle.GetPiece(First).Hearts, battle.GetPiece(First).Place));
        Assert.True(battle.GetPiece(TheBadger).IsStuck);
    }

    [Fact]
    public void DiggingInTakesItOffTheMapUntilItBurstsUp()
    {
        Battle battle = CreateForRaiders(".......\nb.....A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.DigIn(TheBadger, new GridPlace(4, 0)));

        Assert.Equal((true, false), (battle.GetPiece(TheBadger).IsUnderground, battle.GetPiece(TheBadger).IsHere));
        Assert.Equal(Battle.Nobody, battle.FindPieceAt(new GridPlace(0, 0)));
        Assert.Null(battle.Winner);

        Do(battle, BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        Assert.Equal((false, new GridPlace(4, 0)), (battle.GetPiece(TheBadger).IsUnderground, battle.GetPiece(TheBadger).Place));
        Assert.Equal(TheBadger, battle.FindPieceAt(new GridPlace(5, 1)));
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(5, 0)]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    public void WhoeverStandsOnOneOfTheFourTilesIsHitAndPushedToTheNearestFreeOne(int column, int row)
    {
        Battle battle = CreateForRaiders("........\nb.......\n.......A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.DigIn(TheBadger, new GridPlace(4, 0)));
        battle.MoveTo(First, new GridPlace(column, row));

        Do(battle, BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        PieceState hit = battle.GetPiece(First);
        Assert.Equal(3, hit.Hearts);
        Assert.False(new GridArea(new GridPlace(4, 0), 2).Contains(hit.Place));
        Assert.InRange(hit.Place.GetStepsTo(new GridPlace(column, row)), 1, 2);
        Assert.Equal(new GridPlace(4, 0), battle.GetPiece(TheBadger).Place);
    }

    [Fact]
    public void FourOnTheFourTilesAllFindAPlaceOfTheirOwn()
    {
        Battle battle = CreateForRaiders(
            "........\n....AC..\nb...DE..", Badger(), Somebody("A"), Somebody("C"), Somebody("D"), Somebody("E"));
        Do(battle, BattleCommand.DigIn(TheBadger, new GridPlace(4, 0)), BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        GridPlace[] places = [.. Enumerable.Range(1, 4).Select(piece => battle.GetPiece(piece).Place)];
        Assert.Equal(4, places.Distinct().Count());
        Assert.All(places, place => Assert.False(battle.GetArea(TheBadger).Contains(place)));
        Assert.All(Enumerable.Range(1, 4), piece => Assert.Equal(3, battle.GetPiece(piece).Hearts));
    }

    [Fact]
    public void WhoeverHasNowhereToGoIsOutWhenItBurstsUp()
    {
        Battle battle = CreateForRaiders("#######\n..#..#.\nb.#A.#C", Badger(), Somebody("A"), Somebody("C"));
        Do(battle, BattleCommand.DigIn(TheBadger, new GridPlace(3, 0)), BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        // Behind the walls would be room enough, but nobody is thrown over a wall.
        Assert.True(battle.GetPiece(First).IsOut);
        Assert.Equal(new GridPlace(3, 0), battle.GetPiece(TheBadger).Place);
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(5, 0)]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    public void ADitchOnOneOfTheFourTilesHoldsIt(int column, int row)
    {
        Battle battle = CreateForRaiders("........\nb.......\n.......A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.DigIn(TheBadger, new GridPlace(4, 0)));
        battle.SetEarth(new GridPlace(column, row), Earth.Ditch);

        Do(battle, BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        Assert.True(battle.GetPiece(TheBadger).IsStuck);
    }

    [Theory]
    [InlineData("=.......", 1, nameof(Refusal.None))]
    [InlineData("...=....", 2, nameof(Refusal.CannotComeUpThere))]
    [InlineData("...#....", 2, nameof(Refusal.CannotComeUpThere))]
    [InlineData("...*....", 2, nameof(Refusal.CannotComeUpThere))]
    [InlineData("...^....", 2, nameof(Refusal.None))]
    [InlineData("...-....", 2, nameof(Refusal.None))]
    [InlineData("........", 7, nameof(Refusal.CannotComeUpThere))]
    [InlineData("........", 0, nameof(Refusal.StandsThere))]
    public void ItBurstsUpOnlyOnGroundThatCanBeDug(string topRow, int column, string refusal)
    {
        BadgerStage stage = Calm with { BurrowSteps = 6 };
        Battle battle = CreateForRaiders($"{topRow}...\nb..........\n..........A", Badger(stages: stage), Somebody("A"));

        // The badger stands in the lower two rows, so the top row counts only for a place one row higher.
        GridPlace place = column == 0 ? new GridPlace(0, 1) : new GridPlace(column, 1);
        Assert.Equal(refusal, Check(battle, BattleCommand.DigIn(TheBadger, place)).ToString());
    }

    [Fact]
    public void ItIsStuckUntilTheEndOfItsNextTurnAndThenTheDitchFallsIn()
    {
        Battle battle = Charge("...-....\nb.......\n.......A", 5, Badger(), Somebody("A"));

        // The turn in which it got stuck is over, because it could do nothing more.
        Assert.Equal((Side.Villagers, 3), (battle.Turn, battle.Round));
        Assert.True(battle.GetPiece(TheBadger).IsStuck);

        Do(battle, BattleCommand.EndTurn);

        // Its next turn is over too, and it has climbed out.
        Assert.Equal((Side.Villagers, 4), (battle.Turn, battle.Round));
        Assert.False(battle.GetPiece(TheBadger).IsStuck);
        Assert.Equal(Earth.Level, battle.GetEarth(new GridPlace(3, 2)));
        Assert.Equal(AnnouncedDeed.None, battle.Announced.Deed);
    }

    [Fact]
    public void TheGroundWhereItWasStuckCanBeDugAgain()
    {
        Battle battle = Charge("...-....\nb.......\n.......D", 5, Badger(), Digger("D"));
        Do(battle, BattleCommand.EndTurn);
        battle.MoveTo(TheBadger, new GridPlace(6, 1));
        battle.MoveTo(First, new GridPlace(4, 2));

        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Dig(First, new GridPlace(3, 2), new GridPlace(5, 2))));
    }

    [Fact]
    public void TwoDitchesHoldItOnlyOnceAndBothFallIn()
    {
        Battle battle = Charge("...-....\nb..-....\n.......A", 5, Badger(), Somebody("A"));
        Do(battle, BattleCommand.EndTurn);

        Assert.False(battle.GetPiece(TheBadger).IsStuck);
        Assert.Equal((Earth.Level, Earth.Level), (battle.GetEarth(new GridPlace(3, 1)), battle.GetEarth(new GridPlace(3, 2))));
    }

    [Fact]
    public void ItNeverDoesTheSameThingInTheSamePlaceTwiceInARow()
    {
        // Two whom it cannot push aside stop it before its first step, so it still stands in the same place.
        Battle battle = CreateForRaiders("..C.....\nb.A.....\n..#.....", Badger(), Somebody("A"), Somebody("C"));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 1)), BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));

        Assert.Equal(new GridPlace(0, 1), battle.GetPiece(TheBadger).Place);
        Assert.Equal(Refusal.DidItJustBefore, Check(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 1))));
    }

    [Fact]
    public void ItGetsAngrierAndCallsRaidersWhoseHolesShowThemBefore()
    {
        PieceKind raider = Somebody("c");
        string drawing = "..A...*\nb......\n......C";
        BattleSetup setup = CreateSetup(drawing, Badger(stages: [Calm, Angry, Furious]), Somebody("A", strikes: 4), Somebody("C"));
        setup = setup with
        {
            Pieces = [.. setup.Pieces, new BattlePiece("Called", raider, Side.Raiders, new GridPlace(6, 2)) { CalledInStage = 1 }],
        };
        Assert.Empty(setup.FindMistakes());
        Battle battle = Begin(drawing, setup);
        const int called = 3;
        Assert.Equal((true, PieceState.NotCalled), (battle.GetPiece(called).IsWaiting, battle.GetPiece(called).ComesInRound));

        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });
        Do(battle, BattleCommand.Strike(First, TheBadger));

        Assert.Equal((8, 3), (battle.GetPiece(TheBadger).Hearts, battle.GetPiece(called).ComesInRound));
        Assert.Equal(Battle.Nobody, battle.FindNextOutOf(new GridPlace(6, 2), battle.Round + 1));

        Do(battle, BattleCommand.EndTurn);
        Assert.Equal((2, called), (battle.Round, battle.FindNextOutOf(new GridPlace(6, 2), battle.Round + 1)));

        Do(battle, BattleCommand.EndTurn, BattleCommand.EndTurn);
        Assert.True(battle.GetPiece(called).IsHere);
    }

    [Fact]
    public void AnAngrierBadgerChargesFarther()
    {
        Battle battle = CreateForRaiders("...........\nb..........\n..........A", Badger(stages: [Calm, Angry]), Somebody("A"));
        Assert.Equal(6, Badgers.FindChargeTo(battle, new GridPlace(6, 1)).Steps);

        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { Hearts = 8 });

        Assert.Equal(8, Badgers.FindChargeTo(battle, new GridPlace(8, 1)).Steps);
    }

    [Fact]
    public void ANewStageWhileItIsStuckLeavesACloudWhenItClimbsOut()
    {
        Battle battle = Charge("...-....\nb..A....\n........\n.......C", 6, Badger(stages: [Calm, Furious]), Somebody("A", strikes: 9), Somebody("C"));
        Assert.True(battle.GetPiece(TheBadger).IsStuck);
        battle.MoveTo(First, new GridPlace(4, 2));

        Do(battle, BattleCommand.Strike(First, TheBadger));
        Assert.Equal((3, 0), (battle.GetPiece(TheBadger).Hearts, battle.Cloud.LastRound));
        Assert.True(battle.GetPiece(TheBadger).IsStuck);

        Do(battle, BattleCommand.EndTurn);

        Assert.False(battle.GetPiece(TheBadger).IsStuck);
        Assert.Equal(new GridArea(new GridPlace(1, 1), 4), battle.Cloud.Area);
        Assert.True(battle.IsInCloud(battle.GetArea(First)));
    }

    [Fact]
    public void WhoeverEndsATurnInTheCloudLosesAHeartUntilItIsGoneAfterTwoRounds()
    {
        Battle battle = Create("..A-....C\nb.......c\n.........", Badger(stages: Calm with { LeavesCloud = true }), Somebody("A"), Somebody("c"), Somebody("C"));
        battle.MoveTo(TheBadger, new GridPlace(3, 1));
        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });
        battle.MoveTo(First, new GridPlace(2, 0));
        battle.MoveTo(Second, new GridPlace(5, 0));
        Do(battle, BattleCommand.EndTurn, BattleCommand.EndTurn);

        // Nobody has ended a turn in it yet.
        Assert.Equal((5, 5, 2), (battle.GetPiece(First).Hearts, battle.GetPiece(Second).Hearts, battle.Round));

        for (int round = 0; round < 3; round++)
        {
            Do(battle, BattleCommand.EndTurn, BattleCommand.EndTurn);
        }

        Assert.Equal((3, 3, 12), (battle.GetPiece(First).Hearts, battle.GetPiece(Second).Hearts, battle.GetPiece(TheBadger).Hearts));
        Assert.False(battle.IsInCloud(battle.GetArea(First)));
        Assert.Equal(5, battle.GetPiece(3).Hearts);
    }

    [Fact]
    public void WhenItIsDrivenOffAllOthersRunAfterIt()
    {
        Battle battle = Create("..A..\nb...c", Badger(), Somebody("A", strikes: 12), Somebody("c"));
        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });

        Do(battle, BattleCommand.Strike(First, TheBadger));

        Assert.Equal(Side.Villagers, battle.Winner);
        Assert.True(battle.GetPiece(Second).IsHere);
    }

    [Fact]
    public void BothSidesKnowWhereItIsAndWhatItAnnouncedAlsoInTheDark()
    {
        Battle battle = CreateForRaiders("...........\nb.........A", hidden: true, Badger(), Somebody("A", sight: 1));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 0)));
        SideView view = new(battle, Side.Villagers);

        Assert.Equal(TileSight.Hidden, view.GetTile(new GridPlace(3, 0)).Sight);
        Assert.Equal(battle.Announced, view.Announced);
        Assert.Equal(new GridPlace(0, 0), view.FindPiece(TheBadger)!.Value.State.Place);

        // To strike it, somebody still has to see it.
        battle.MoveTo(First, new GridPlace(2, 1));
        battle.SetEarth(new GridPlace(1, 1), Earth.Level);
        Assert.Equal(battle.SeesPiece(Side.Villagers, TheBadger), Check(battle, BattleCommand.Strike(First, TheBadger)) == Refusal.None);
    }

    [Fact]
    public void ItAnnouncesNothingWhereItsSideHasNeverBeen()
    {
        Battle battle = CreateForRaiders("...........\nb.........A", hidden: true, Badger(sight: 3), Somebody("A"));

        // A longer charge would tell its side that there is no wall in the dark.
        Assert.Equal(new GridPlace(3, 0), Assert.Single(List(battle), command => command.Kind == CommandKind.AnnounceCharge).Place);
        Assert.Equal(Refusal.CannotComeUpThere, Check(battle, BattleCommand.DigIn(TheBadger, new GridPlace(4, 0))));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.DigIn(TheBadger, new GridPlace(3, 0))));
    }

    [Fact]
    public void TheDangerIsExactlyWhatItAnnounced()
    {
        Battle battle = CreateForRaiders("........\nb.......\n.......A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 1)));
        bool[] marks = new bool[24];
        new DangerFinder(8, 3).Find(new SideView(battle, Side.Villagers), Battle.Nobody, marks);

        Assert.Equal(
            Enumerable.Range(0, battle.Announced.TileCount).Select(battle.Announced.GetTile).Select(battle.Setup.Map.GetIndex).Order(),
            Enumerable.Range(0, 24).Where(index => marks[index]));
    }

    [Fact]
    public void NobodyCanLetItActTwice()
    {
        Battle battle = CreateForRaiders("...w.\nb....\n....A", Badger(), Somebody("A"), Whistler("w"));
        battle.MoveTo(Second, new GridPlace(2, 1));
        Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(3, 1)));

        Assert.Equal(Refusal.CannotDoThat, Check(battle, BattleCommand.Whistle(Second, TheBadger)));
    }

    [Fact]
    public void ASetupWithTwoBadgersOrOneOfTheVillagersIsWrong()
    {
        BattleSetup setup = CreateSetup("......\nb..c..\n.....A", Badger(), Badger("c"), Somebody("A"));
        Assert.Contains(setup.FindMistakes(), mistake => mistake.Contains("2 badgers", StringComparison.Ordinal));

        setup = CreateSetup("......\nB.....\n.....a", Badger("B"), Somebody("a"));
        Assert.Contains(setup.FindMistakes(), mistake => mistake.Contains("belongs to the raiders", StringComparison.Ordinal));
    }

    [Fact]
    public void LookingAtWhatItCouldDoAndDoingItMakesNoGarbage()
    {
        Battle battle = CreateForRaiders("..A.......\nb...^.....\n.....-....", Badger(), Somebody("A"));
        Battle trial = battle.Copy();
        List<BattleCommand> commands = [];

        GarbageCheck.AssertMakesNone(() =>
        {
            commands.Clear();
            Badgers.AddAnnouncements(battle, commands);

            foreach (BattleCommand command in commands)
            {
                trial.CopyFrom(battle);
                BattleRules.DoLastThing(trial, command);
                Badgers.CarryOut(trial);
            }
        });
    }

    /// <summary>Begins a battle in which it is the turn of the raiders. The villagers have done nothing.</summary>
    private static Battle CreateForRaiders(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        return CreateForRaiders(drawing, hidden: false, kinds);
    }

    private static Battle CreateForRaiders(string drawing, bool hidden, params ReadOnlySpan<PieceKind> kinds)
    {
        Battle battle = hidden ? CreateHidden(drawing, kinds) : Create(drawing, kinds);
        Do(battle, BattleCommand.EndTurn);
        return battle;
    }

    /// <summary>Lets the badger charge to the right. It stands in the drawing already, and nobody moves meanwhile.</summary>
    private static Battle Charge(string drawing, int steps, params ReadOnlySpan<PieceKind> kinds)
    {
        Battle battle = CreateForRaiders(drawing, kinds);
        GridPlace place = battle.GetPiece(TheBadger).Place;
        Announce(battle, new BattleCommand(CommandKind.AnnounceCharge, TheBadger, place with { Column = place.Column + FindSteps(battle) }, default, Battle.Nobody));
        Assert.Equal(AnnouncedDeed.Charge, battle.Announced.Deed);
        Assert.InRange(battle.Announced.Steps, Math.Min(steps, 1), 8);
        Do(battle, BattleCommand.EndTurn, BattleCommand.CarryOut(TheBadger));
        return battle;
    }

    private static int FindSteps(Battle battle)
    {
        GridPlace place = battle.GetPiece(TheBadger).Place;
        return Enumerable.Range(1, 8).Last(steps =>
            Badgers.FindChargeTo(battle, place with { Column = place.Column + steps }).Direction == GridDirection.Right
            && Badgers.FindChargeTo(battle, place with { Column = place.Column + steps }).Steps == steps);
    }

    /// <summary>Lets the badger announce something, and ends the turn of its side.</summary>
    private static void Announce(Battle battle, BattleCommand command)
    {
        Do(battle, command);

        if (battle.Turn == Side.Raiders)
        {
            Do(battle, BattleCommand.EndTurn);
        }
    }

    private static Refusal Check(Battle battle, BattleCommand command)
    {
        return new BattleRules(battle.Setup).Check(battle, command);
    }

    private static List<BattleCommand> List(Battle battle)
    {
        List<BattleCommand> commands = [];
        new BattleRules(battle.Setup).ListCommands(battle, commands);
        return commands;
    }

    private static void Do(Battle battle, params ReadOnlySpan<BattleCommand> commands)
    {
        BattleRules rules = new(battle.Setup);

        foreach (BattleCommand command in commands)
        {
            rules.Do(battle, command);
        }
    }
}
