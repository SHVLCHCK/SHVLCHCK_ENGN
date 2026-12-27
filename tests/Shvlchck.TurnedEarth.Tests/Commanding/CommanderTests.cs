// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Commanding;

public sealed class CommanderTests
{
    private const int First = 0;
    private const int Second = 1;

    private static readonly Confirming OnlyWhatCannotBeTakenBack = new()
    {
        Going = false,
        Uncovering = true,
        Striking = true,
        Helping = true,
        EndOfTurn = true,
    };
    private static readonly Confirming Everything = OnlyWhatCannotBeTakenBack with { Going = true };

    [Fact]
    public void PointingSaysWhatAPressWouldDo()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));

        Point(commander, 0);
        Assert.Equal((OfferKind.Choose, First), (commander.Offer.Kind, commander.Offer.Piece));

        Point(commander, 2);
        Assert.Equal(OfferKind.Nothing, commander.Offer.Kind);
        Assert.Equal(Battle.Nobody, commander.Chosen);
    }

    [Fact]
    public void AChosenOneShowsWhereTheyCanGoAndWhomTheyCanStrike()
    {
        Commander commander = Start("A...bc", Somebody("A"), Somebody("b"), Somebody("c"));

        Press(commander, 0);

        Assert.Equal(First, commander.Chosen);
        Assert.Equal([new(1, 0), new(2, 0), new(3, 0)], commander.Places);
        Assert.Equal([Second], commander.Targets);
    }

    [Fact]
    public void GoingShowsItsWayAndNeedsOnePress()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));
        Press(commander, 0);

        Point(commander, 2);
        Assert.Equal((OfferKind.Go, 2), (commander.Offer.Kind, commander.Offer.Steps));
        Assert.Equal([new(0, 0), new(1, 0), new(2, 0)], commander.Way);

        Press(commander, 2);

        DoneCommand done = Assert.Single(commander.Done);
        Assert.Equal(BattleCommand.Go(First, new GridPlace(2, 0)), done.Command);
        Assert.Equal(3, done.Way.Count);
        Assert.Equal(First, commander.Chosen);
        Assert.Empty(commander.Places);
    }

    [Fact]
    public void AStrikeShowsWhatItWillDoAndNeedsTwoPresses()
    {
        Commander commander = Start("A...b..", Somebody("A", pushes: true), Somebody("b"));
        Press(commander, 0);

        Press(commander, 4);

        Assert.Empty(commander.Done);
        Assert.Equal(commander.Proposal, commander.Offer);
        Assert.Equal((OfferKind.Strike, 3, Second), (commander.Offer.Kind, commander.Offer.Steps, commander.Offer.Target));
        Assert.Equal(new BlowResult { HeartsFromBlow = 2, PushedTo = new GridPlace(5, 0) }, commander.Offer.Blow);

        Press(commander, 4);

        Assert.Equal(
            [BattleCommand.Go(First, new GridPlace(3, 0)), BattleCommand.Strike(First, Second)],
            commander.Done.Select(done => done.Command));
        Assert.Equal((new GridPlace(5, 0), 3), (commander.Battle.GetPiece(Second).Place, commander.Battle.GetPiece(Second).Hearts));
        Assert.Equal(Battle.Nobody, commander.Chosen);
    }

    [Fact]
    public void AProposalStaysWhileTheMouseLooksElsewhere()
    {
        Commander commander = Start("A...b..", Somebody("A"), Somebody("b"));
        Press(commander, 0);
        Press(commander, 4);

        Point(commander, 1);
        Assert.Equal(OfferKind.Strike, commander.Offer.Kind);

        // Nothing is there, so this only cancels.
        Press(commander, 6);

        Assert.Null(commander.Proposal);
        Assert.Equal(First, commander.Chosen);
        Assert.Empty(commander.Done);
    }

    [Fact]
    public void AnotherTileTakesThePlaceOfAProposal()
    {
        Commander commander = Start("A...b..", Everything, Somebody("A"), Somebody("b"));
        Press(commander, 0);
        Press(commander, 4);

        Press(commander, 1);
        Assert.Equal(OfferKind.Go, commander.Proposal?.Kind);

        Press(commander, 1);

        Assert.Equal(new GridPlace(1, 0), commander.Battle.GetPiece(First).Place);
        Assert.Null(commander.Proposal);
    }

    [Fact]
    public void GoingBackUndoesOneThingAfterTheOther()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));
        Press(commander, 0);
        Press(commander, 2);
        Assert.False(commander.CanTakeBack && commander.Proposal is not null);
        Assert.True(commander.CanTakeBack);

        commander.Step(new CommanderInput { IsBackPressed = true });
        Assert.Equal((new GridPlace(0, 0), First), (commander.Battle.GetPiece(First).Place, commander.Chosen));
        Assert.Equal(3, commander.Places.Count);
        Assert.False(commander.CanTakeBack);

        commander.Step(new CommanderInput { IsBackPressed = true });
        Assert.Equal(Battle.Nobody, commander.Chosen);
        Assert.False(commander.CanGoBack);
    }

    [Fact]
    public void GoingBackCancelsAProposalFirst()
    {
        Commander commander = Start("Ab", Somebody("A"), Somebody("b"));
        Press(commander, 0);
        Press(commander, 1);

        commander.Step(new CommanderInput { IsBackPressed = true });

        Assert.Null(commander.Proposal);
        Assert.Equal(First, commander.Chosen);
    }

    [Fact]
    public void SomebodyWhoWentBeforeCanBeChosenAgainAndTakenBack()
    {
        Commander commander = Start("A..B..c", Somebody("A", steps: 1), Somebody("B", steps: 1), Somebody("c"));
        Press(commander, 0);
        Press(commander, 1);
        Press(commander, 3);
        Assert.Equal(Second, commander.Chosen);

        Press(commander, 1);
        commander.Step(new CommanderInput { IsBackPressed = true });

        Assert.Equal(new GridPlace(0, 0), commander.Battle.GetPiece(First).Place);
    }

    [Fact]
    public void EndingTheTurnAsksWhileSomebodyCouldStillDoSomething()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));

        commander.Step(new CommanderInput { IsEndTurnPressed = true });
        Assert.Equal((Side.Villagers, OfferKind.EndTurn), (commander.Battle.Turn, commander.Offer.Kind));

        commander.Step(new CommanderInput { IsEndTurnPressed = true });
        Assert.Equal(Side.Raiders, commander.Battle.Turn);
    }

    [Fact]
    public void EndingTheTurnDoesNotAskWhenNobodyCanDoAnything()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));
        Press(commander, 0);
        Press(commander, 2);
        Assert.Equal(0, commander.CountIdle());

        commander.Step(new CommanderInput { IsEndTurnPressed = true });

        Assert.Equal(Side.Raiders, commander.Battle.Turn);
    }

    [Fact]
    public void AnyPressOnTheMapCancelsTheEndOfTheTurn()
    {
        Commander commander = Start("A....b", Somebody("A"), Somebody("b"));
        commander.Step(new CommanderInput { IsEndTurnPressed = true });

        Press(commander, 0);

        Assert.Null(commander.Proposal);
        Assert.Equal(Battle.Nobody, commander.Chosen);
        Assert.Equal(Side.Villagers, commander.Battle.Turn);
    }

    [Fact]
    public void FinishingEndsOnlyTheChosenOne()
    {
        Commander commander = Start("A..B..c", Somebody("A"), Somebody("B"), Somebody("c"));
        commander.Step(new CommanderInput { IsFinishPressed = true });
        Assert.Empty(commander.Done);

        Press(commander, 0);
        commander.Step(new CommanderInput { IsFinishPressed = true });

        Assert.True(commander.Battle.GetPiece(First).IsFinished);
        Assert.Equal((Battle.Nobody, Side.Villagers), (commander.Chosen, commander.Battle.Turn));
    }

    [Fact]
    public void NextAndPreviousChooseWhoeverCanStillDoSomething()
    {
        Commander commander = Start(
            "A..B..C.d", Somebody("A"), Somebody("B"), Somebody("C"), Somebody("d"));

        Assert.Equal(0, ChooseNext(commander, 1));
        Assert.Equal(1, ChooseNext(commander, 1));
        commander.Step(new CommanderInput { IsFinishPressed = true });
        Assert.Equal(0, ChooseNext(commander, 1));
        Assert.Equal(2, ChooseNext(commander, 1));
        Assert.Equal(0, ChooseNext(commander, 1));
        Assert.Equal(2, ChooseNext(commander, -1));
    }

    [Fact]
    public void SomebodyLargeGoesToThePlaceThatCoversTheTile()
    {
        Commander commander = Start(
            """
            .....
            A...b
            """,
            Somebody("A", size: 2, steps: 9),
            Somebody("b"));
        Press(commander, 1);
        Assert.Equal(First, commander.Chosen);

        // Nobody large can have the lower left tile here, because the other one stands beside it.
        Point(commander, 3);

        Assert.Equal((OfferKind.Go, new GridPlace(2, 0)), (commander.Offer.Kind, commander.Offer.Place));
    }

    [Fact]
    public void NothingCanBeDoneAfterTheBattle()
    {
        Commander commander = Start("Ab", Somebody("A", strikes: 5), Somebody("b"));
        Press(commander, 0);
        Press(commander, 1);
        Press(commander, 1);
        Assert.Equal(Side.Villagers, commander.Battle.Winner);

        Press(commander, 0);
        commander.Step(new CommanderInput { IsEndTurnPressed = true });
        Assert.Equal(Battle.Nobody, ChooseNext(commander, 1));

        Assert.Empty(commander.Done);
        Assert.Equal(OfferKind.Nothing, commander.Offer.Kind);
    }

    private static Commander Start(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        return Start(drawing, OnlyWhatCannotBeTakenBack, kinds);
    }

    private static Commander Start(string drawing, Confirming confirming, params ReadOnlySpan<PieceKind> kinds)
    {
        return new Commander(Create(drawing, kinds), confirming);
    }

    private static void Point(Commander commander, int column)
    {
        commander.Step(new CommanderInput { Tile = new GridPlace(column, 0) });
    }

    private static void Press(Commander commander, int column)
    {
        commander.Step(new CommanderInput { Tile = new GridPlace(column, 0), IsChoosePressed = true });
    }

    private static int ChooseNext(Commander commander, int steps)
    {
        commander.Step(new CommanderInput { StepsToNext = steps });
        return commander.Chosen;
    }
}
