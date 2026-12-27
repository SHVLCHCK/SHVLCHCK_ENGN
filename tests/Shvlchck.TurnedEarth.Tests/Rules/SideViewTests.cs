// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

public sealed class SideViewTests
{
    [Fact]
    public void ItHasOnlyWhoeverIsInSight()
    {
        Battle battle = CreateHidden("A...b.....c", Somebody("A", sight: 5), Somebody("b", sight: 5), Somebody("c", sight: 5));

        SideView view = new(battle, Side.Villagers);

        Assert.Equal(["A", "b"], view.Pieces.ToArray().Select(piece => piece.Name));
        Assert.Equal("b", view.FindPieceAt(new GridPlace(4, 0))?.Name);
        Assert.Null(view.FindPieceAt(new GridPlace(10, 0)));
        Assert.Null(view.FindPiece(2));
        Assert.Equal(["A", "b", "c"], new SideView(battle, Side.Raiders).Pieces.ToArray().Select(piece => piece.Name));
    }

    [Fact]
    public void AHiddenTileSaysNothingAndADarkOneWhatWasSeenLast()
    {
        Battle battle = CreateHidden("A...-..^b", Somebody("A", sight: 4, steps: 4), Somebody("b"));
        SideView view = new(battle, Side.Villagers);
        Assert.Equal(default, view.GetTile(new GridPlace(7, 0)));
        Assert.Equal((TileSight.Seen, Earth.Ditch), (view.GetTile(new GridPlace(4, 0)).Sight, view.GetTile(new GridPlace(4, 0)).Earth));

        // Now nobody is left who sees the ditch, and somebody fills it.
        battle.MoveTo(0, new GridPlace(0, 0));
        battle.TakeHearts(0, 5);
        battle.LookAround();
        battle.SetEarth(new GridPlace(4, 0), Earth.Level);
        battle.LookAround();
        view.Update(battle);

        Assert.Equal((TileSight.Remembered, Earth.Ditch), (view.GetTile(new GridPlace(4, 0)).Sight, view.GetTile(new GridPlace(4, 0)).Earth));
    }

    [Fact]
    public void NobodySeesHowManyCakesTheOthersHaveOrWhatTheyDidInTheirTurn()
    {
        Battle battle = Create("AB.c", Feeder("A"), Somebody("B"), Somebody("c"));
        battle.TakeHearts(1, 1);
        new BattleRules(battle.Setup).Do(battle, BattleCommand.Feed(0, 1));

        Assert.Equal(1, new SideView(battle, Side.Villagers).FindPiece(0)?.State.UsesLeft);
        PieceState seen = new SideView(battle, Side.Raiders).FindPiece(0)!.Value.State;
        Assert.Equal((2, false), (seen.UsesLeft, seen.IsFinished));
    }

    [Fact]
    public void AHoleShowsWhoComesNextToWhoeverSeesItOneRoundBefore()
    {
        const string Drawing = "A..*....b.....*";
        BattleSetup setup = CreateSetup(Drawing, Somebody("A", sight: 5), Somebody("b", sight: 5));
        Battle battle = Begin(Drawing, setup with
        {
            HasHiddenAreas = true,
            Pieces =
            [
                .. setup.Pieces,
                new BattlePiece("Rat", Somebody("r"), Side.Raiders, new GridPlace(3, 0), ComesInRound: 3),
                new BattlePiece("Boar", Somebody("r"), Side.Raiders, new GridPlace(14, 0), ComesInRound: 2),
            ],
        });
        Assert.True(new SideView(battle, Side.Villagers).Arrivals.IsEmpty);
        Assert.Equal("Boar", new SideView(battle, Side.Raiders).FindArrivalAt(new GridPlace(14, 0))?.Name);

        BattleRules rules = new(setup);
        rules.Do(battle, BattleCommand.EndTurn);
        rules.Do(battle, BattleCommand.EndTurn);

        SideView villagers = new(battle, Side.Villagers);
        Assert.Equal("Rat", villagers.FindArrivalAt(new GridPlace(3, 0))?.Name);
        Assert.Equal(HoleKind.Open, villagers.GetTile(new GridPlace(3, 0)).Hole);

        // The boar has come, but nobody there sees it, and nobody knows about the rat in the hole as somebody to strike.
        Assert.Equal(["A"], villagers.Pieces.ToArray().Select(piece => piece.Name));
    }

    [Fact]
    public void UpdatingMakesNoGarbage()
    {
        Battle battle = new(TestFiles.Night.Battle);
        SideView view = new(battle, Side.Villagers);

        GarbageCheck.AssertMakesNone(() => view.Update(battle));
    }

    [Fact]
    public void TwoViewsAreTheSameOnlyWhenNothingInSightDiffers()
    {
        Battle battle = CreateHidden("A....^b", Somebody("A", sight: 5), Somebody("b"));
        SideView before = new(battle, Side.Villagers);

        battle.TakeHearts(1, 1);
        Assert.True(before.IsSameAs(new SideView(battle, Side.Villagers)));

        battle.TakeHearts(0, 1);
        Assert.False(before.IsSameAs(new SideView(battle, Side.Villagers)));
    }
}
