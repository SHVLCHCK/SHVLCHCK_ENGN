// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Fights.OnAGrid;
using Shvlchck.Battles;

namespace Shvlchck.Spaces.Tests.Fights;

/// <summary>Plays the battle in turns with its real data.</summary>
public sealed class GridFightTests
{
    [Fact]
    public void TheOtherSideMovesInItsTurn()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/on-a-grid");
        GridFightSpace space = game.Get<GridFightSpace>();
        Assert.Contains("1", space.TopText);
        game.Play("press end-turn");
        game.PlayUntil("wait 5 steps", () => space.Battle.Round == 2 && !space.IsShowing);

        Assert.Equal(BattleSide.Heroes, space.Battle.Turn);
    }

    [Fact]
    public void TheChosenBlockGoesToTheTileThatIsPointedAt()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/on-a-grid");
        GridFightSpace space = game.Get<GridFightSpace>();
        game.Play("wait 2 steps");
        BattleFighter fighter = space.Turns.Chooser.Fighter!;
        int column = fighter.Area.Place.Column;
        game.Play("press move-right\nwait 2 steps\npress choose\nwait 1 step");

        Assert.Equal(column + 1, space.Battle.Fighters[fighter.Number].Area.Place.Column);
        Assert.True(space.IsShowing);
        game.PlayUntil("wait 1 step", () => !space.IsShowing);
    }

    [Fact]
    public void WhoDoesNothingLosesAndCanBeginAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/on-a-grid");
        GridFightSpace space = game.Get<GridFightSpace>();
        Battle before = space.Battle;
        game.PlayUntil("press end-turn\nwait 20 steps", () => space.Turns.AreOver && !space.IsShowing, mostTimes: 900);
        Assert.NotEqual(BattleSide.Heroes, space.Battle.Winner);

        game.Play("press choose");
        Assert.NotSame(before, space.Battle);
        Assert.Equal(1, space.Battle.Round);
    }
}
