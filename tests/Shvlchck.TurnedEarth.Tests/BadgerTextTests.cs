// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>What the player reads and sees of the badger, with the texts of the real game.</summary>
public sealed class BadgerTextTests
{
    private const int TheBadger = 0;
    private const int First = 1;

    private static readonly HudTexts Texts = TestFiles.Den.Hud.Texts;
    private static readonly GridPlace ChargeGoal = new(6, 1);

    [Fact]
    public void ThePreviewSaysThatABlowDoesNothingAndWhy()
    {
        Commander commander = Start(Create("........\nb.A.....", Badger(), Somebody("A")));
        Press(commander, new GridPlace(2, 0));
        Point(commander, new GridPlace(0, 0));

        Assert.True(commander.Offer.Blow.IsShruggedOff);
        Assert.StartsWith(
            "A strikes b, and nothing happens: its thick skin shrugs off every blow until it is stuck in a ditch.", OfferText.Describe(commander, Texts));
    }

    [Fact]
    public void PointingAtItSaysHowToBeatIt()
    {
        Commander commander = Start(Create("........\nb.....A.", Badger(), Somebody("A")));
        Point(commander, new GridPlace(1, 1));

        Assert.Equal("b always does next what is marked. Lure it into a ditch, because no other blow hurts it.", OfferText.Describe(commander, Texts));
    }

    [Fact]
    public void AWayIntoItsWayOrIntoTheCloudHasAWarning()
    {
        Battle battle = CreateAnnounced("........A.\nb.........\n..........", Badger(), Somebody("A"));
        Commander commander = Start(battle);
        Press(commander, new GridPlace(8, 2));

        Point(commander, new GridPlace(7, 1));
        Assert.Contains("Careful: the badger comes there next, and A would be hit.", OfferText.Describe(commander, Texts));
        Point(commander, new GridPlace(8, 1));
        Assert.DoesNotContain("Careful", OfferText.Describe(commander, Texts));
    }

    [Fact]
    public void ThePlayerReadsWhatItAnnouncesAndWhatCameOfIt()
    {
        Battle battle = Create("..........\nb..A......\n..........", Badger(), Somebody("A"));
        Do(battle, BattleCommand.EndTurn);
        Commander commander = Watch(battle);

        DoneCommand announcing = commander.DoForComputer(BattleCommand.AnnounceCharge(TheBadger, ChargeGoal));
        Assert.Equal("b gets ready to charge, up to 6 tiles far. A ditch in its way stops it.", WatchingText.Describe(announcing, Texts));
        EndTurn(battle);

        DoneCommand charging = commander.DoForComputer(BattleCommand.CarryOut(TheBadger));
        Assert.Equal("b charges. A loses 3 of 5 hearts.", WatchingText.Describe(charging, Texts));
    }

    [Fact]
    public void ThePlayerReadsThatItIsStuckAndThatItClimbsOut()
    {
        Battle battle = CreateAnnounced(
            "..........\nb...-.....\n.........A",
            Badger(stages: [new BadgerStage(Hearts: 12, ChargeSteps: 6, BurrowSteps: 8, LeavesCloud: true)]),
            Somebody("A"));
        Commander commander = Watch(battle);
        EndTurn(battle);

        string charge = WatchingText.Describe(commander.DoForComputer(BattleCommand.CarryOut(TheBadger)), Texts);
        Assert.EndsWith("b is stuck in the ditch. Now every blow counts!", charge);

        // It is alone and can do nothing, so its whole turn is over as soon as the villagers end theirs.
        EndTurnOf(commander, Side.Villagers);

        Assert.Equal((Side.Villagers, 4), (battle.Turn, battle.Round));
        Assert.Equal(["b climbs out, and the ditch falls in. It leaves a stink cloud."], WatchingText.ListHappened(commander.Happened, Texts));
    }

    [Fact]
    public void ThePlayerReadsWhomTheCloudHurtsAtTheEndOfTheirOwnTurn()
    {
        Battle battle = Create(
            "..........\nb..A......\n..........\n.........c",
            Badger(stages: [new BadgerStage(Hearts: 12, ChargeSteps: 6, BurrowSteps: 8, LeavesCloud: true)]),
            Somebody("A"),
            Somebody("c"));
        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });
        Do(battle, BattleCommand.EndTurn, BattleCommand.EndTurn);
        battle.MoveTo(First, new GridPlace(2, 2));
        Commander commander = Watch(battle);

        EndTurnOf(commander, Side.Villagers);

        Assert.Equal(["A stands in the stink cloud and loses 1 of 5 hearts."], WatchingText.ListHappened(commander.Happened, Texts));
    }

    [Fact]
    public void WhoeverIsHitInTheDarkHasNoName()
    {
        Battle battle = CreateHidden("..........\nb..c......\n.........A", Badger(), Somebody("A", sight: 1), Somebody("c"));
        Do(battle, BattleCommand.EndTurn, BattleCommand.AnnounceCharge(TheBadger, ChargeGoal));

        if (battle.Turn == Side.Raiders)
        {
            Do(battle, BattleCommand.EndTurn);
        }

        EndTurn(battle);

        string text = WatchingText.Describe(Watch(battle).DoForComputer(BattleCommand.CarryOut(TheBadger)), Texts);

        Assert.StartsWith("b charges.", text);
        Assert.DoesNotContain("c loses", text);
    }

    [Fact]
    public void ThePanelAndTheTilesSayWhatItWillDoAndWhenBlowsCount()
    {
        Battle battle = CreateAnnounced("..........\nb.........\n.........A", Badger(), Somebody("A"));
        PieceState badger = battle.GetPiece(TheBadger);

        Assert.Equal(
            ["Thick skin: no blow hurts it until it is stuck in a ditch", "Charges next, up to 6 tiles far, as marked"],
            StateText.ListAboutBadger(badger, battle.Announced, Texts));
        Assert.DoesNotContain(Texts.Badger.ThickSkin, StateText.ListAboutBadger(badger with { TurnsStuck = 1 }, Announcement.Nothing, Texts));

        Commander commander = Start(battle);
        Assert.Contains(Texts.States.BadgerCharges, StateText.ListAboutTile(commander, new GridPlace(4, 1), Texts.States));
        Assert.Empty(StateText.ListAboutTile(commander, new GridPlace(9, 1), Texts.States));
    }

    [Fact]
    public void APersonWhoLeadsTheRaidersPointsAtATileAndTheRestHappensByItself()
    {
        Battle battle = Create("..........\nb.........\n.........A", Badger(), Somebody("A"));
        Do(battle, BattleCommand.EndTurn);
        Commander commander = Start(battle);

        Press(commander, new GridPlace(0, 1));
        Assert.Equal(TheBadger, commander.Chosen);
        Point(commander, new GridPlace(4, 2));
        Assert.Equal((OfferKind.Announce, AnnouncedDeed.Charge), (commander.Offer.Kind, commander.Offer.Announcement.Deed));
        PressUntil(commander, new GridPlace(4, 2), () => battle.Announced.Deed != AnnouncedDeed.None);

        EndTurnOf(commander, Side.Raiders);
        EndTurnOf(commander, Side.Villagers);
        commander.Step(default);

        Assert.Equal((AnnouncedDeed.None, ChargeGoal), (battle.Announced.Deed, battle.GetPiece(TheBadger).Place));
    }

    [Fact]
    public void InThePictureItRunsAndWhoeverItHitsIsPushed()
    {
        Battle battle = CreateAnnounced("..........\nb..A......\n..........", Badger(), Somebody("A"));
        EndTurn(battle);
        FigurePlaces figures = new(battle);
        DoneCommand done = Watch(battle).DoForComputer(BattleCommand.CarryOut(TheBadger));

        figures.Step(battle, [done], distance: 1f);
        Assert.InRange(figures.GetPlace(TheBadger, blend: 1f).X, 0.5f, 1.5f);
        figures.Step(battle, [], distance: 99f);

        Assert.Equal(ToCorner(battle, TheBadger), figures.GetPlace(TheBadger, blend: 1f));
        Assert.Equal(ToCorner(battle, First), figures.GetPlace(First, blend: 1f));
    }

    private static Vector2 ToCorner(Battle battle, int piece)
    {
        GridPlace place = battle.GetPiece(piece).Place;
        return new Vector2(place.Column, place.Row);
    }

    private static Battle CreateAnnounced(string drawing, PieceKind badger, PieceKind other)
    {
        Battle battle = Create(drawing, badger, other);
        Do(battle, BattleCommand.EndTurn, BattleCommand.AnnounceCharge(TheBadger, ChargeGoal));
        return battle;
    }

    private static Commander Start(Battle battle)
    {
        return new Commander(battle, TestFiles.Den.Pointing.Confirm);
    }

    private static Commander Watch(Battle battle)
    {
        return new Commander(battle, TestFiles.Den.Pointing.Confirm, viewer: Side.Villagers);
    }

    private static void Point(Commander commander, GridPlace tile)
    {
        commander.Step(new CommanderInput { Tile = tile });
    }

    private static void Press(Commander commander, GridPlace tile)
    {
        commander.Step(new CommanderInput { Tile = tile, IsChoosePressed = true });
    }

    private static void PressUntil(Commander commander, GridPlace tile, Func<bool> isDone)
    {
        for (int press = 0; press < 3 && !isDone(); press++)
        {
            Press(commander, tile);
        }

        Assert.True(isDone());
    }

    private static void EndTurnOf(Commander commander, Side side)
    {
        int round = commander.Battle.Round;

        for (int press = 0; press < 3 && (commander.Battle.Turn, commander.Battle.Round) == (side, round); press++)
        {
            commander.Step(new CommanderInput { IsEndTurnPressed = true });
        }
    }

    /// <summary>Ends the turn of the villagers without the commander, because nobody watches that.</summary>
    private static void EndTurn(Battle battle)
    {
        Assert.Equal(Side.Villagers, battle.Turn);
        Do(battle, BattleCommand.EndTurn);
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
