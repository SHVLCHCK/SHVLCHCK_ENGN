// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests;

public sealed class FigurePlacesTests
{
    private readonly Battle battle = Create("A....b.", Somebody("A", steps: 9, pushes: true), Somebody("b"));

    [Fact]
    public void SomebodyGoesAlongTheirWay()
    {
        FigurePlaces figures = new(battle);

        figures.Step(battle, [Go(4)], distance: 1.5f);
        Assert.Equal(new Vector2(1.5f, 0f), figures.GetPlace(0, blend: 1f));
        Assert.Equal(new Vector2(0.75f, 0f), figures.GetPlace(0, blend: 0.5f));

        figures.Step(battle, [], distance: 9f);
        Assert.Equal(new Vector2(4f, 0f), figures.GetPlace(0, blend: 1f));
    }

    [Fact]
    public void TheNextCommandNeverWaits()
    {
        FigurePlaces figures = new(battle);
        figures.Step(battle, [Go(4)], distance: 0.1f);
        DoneCommand strike = new(BattleCommand.Strike(0, 1), [], new BlowResult { HeartsFromBlow = 2, PushedTo = new GridPlace(6, 0) });

        figures.Step(battle, [strike], distance: 0.5f);

        Assert.Equal(new Vector2(4f, 0f), figures.GetPlace(0, blend: 1f));
        Assert.Equal(new Vector2(5.5f, 0f), figures.GetPlace(1, blend: 1f));
    }

    [Fact]
    public void WhoeverChargesRunsAndWhoeverIsStruckIsPushed()
    {
        FigurePlaces figures = new(battle);
        BlowResult charge = new() { StrikerGoesTo = new GridPlace(4, 0), PushedTo = new GridPlace(6, 0) };

        figures.Step(battle, [new DoneCommand(BattleCommand.Strike(0, 1), [], charge)], distance: 9f);

        Assert.Equal(new Vector2(4f, 0f), figures.GetPlace(0, blend: 1f));
        Assert.Equal(new Vector2(6f, 0f), figures.GetPlace(1, blend: 1f));
    }

    [Fact]
    public void WhoeverIsTakenBackIsThereAtOnce()
    {
        FigurePlaces figures = new(battle);
        figures.Step(battle, [Go(4)], distance: 1f);

        figures.Step(battle, [new DoneCommand(BattleCommand.TakeBack(0), [], null)], distance: 1f);

        Assert.Equal(Vector2.Zero, figures.GetPlace(0, blend: 0f));
    }

    [Fact]
    public void WhoeverComesOutOfTheDarkBeginsAtTheFirstSeenTile()
    {
        FigurePlaces figures = new(battle);

        // The first two places are hidden, so nothing may show how far away they were.
        figures.Step(battle, [Go(4) with { HiddenOnWay = [true, true, false, false, false] }], distance: 0.5f);

        Assert.Equal(new Vector2(2f, 0f), figures.GetPlace(0, blend: 0f));
        Assert.Equal(new Vector2(2.5f, 0f), figures.GetPlace(0, blend: 1f));
    }

    [Fact]
    public void WhoeverGoesIntoTheDarkIsGoneAfterTheLastSeenTile()
    {
        FigurePlaces figures = new(battle);
        SeenPiece somebody = SideView.Describe(battle, 0, Side.Raiders);
        figures.Step(battle, [Go(4) with { Actor = somebody, HiddenOnWay = [false, false, true, true, true] }], distance: 1f);
        Assert.Equal(new Vector2(1f, 0f), figures.GetPlace(0, blend: 1f));

        // They are still seen there for as long as a step takes.
        figures.Step(battle, [], distance: 0.75f);
        Assert.Equal(new Vector2(1f, 0f), figures.GetPlace(0, blend: 1f));
        Assert.Equal(somebody, figures.FindOnTheWay(0));

        figures.Step(battle, [], distance: 0.25f);
        Assert.False(figures.IsAnybodyGoing);
        Assert.Null(figures.FindOnTheWay(0));
        Assert.Equal(new Vector2(4f, 0f), figures.GetPlace(0, blend: 0f));
    }

    private static DoneCommand Go(int column)
    {
        GridPlace[] way = [.. Enumerable.Range(0, column + 1).Select(step => new GridPlace(step, 0))];
        return new DoneCommand(BattleCommand.Go(0, way[^1]), way, null);
    }
}
