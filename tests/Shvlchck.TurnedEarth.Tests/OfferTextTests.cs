// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Checks the texts of the real game, because the player decides by them.</summary>
public sealed class OfferTextTests
{
    private readonly Commander commander = new(
        Create("A...b.c", Somebody("A", pushes: true), Somebody("b", hearts: 5), Somebody("c", hearts: 2)),
        TestFiles.Game.Pointing.Confirm);

    [Fact]
    public void ItLeadsThroughATurn()
    {
        Assert.Equal("Choose somebody.", Point(3));
        Assert.Equal("Choose A.", Point(0));
        Assert.Equal("A: choose a blue tile to go to, or somebody on a red one to strike.", Press(0));
        Assert.Equal("A goes there with 2 of 3 steps.", Point(2));
        Assert.Equal("A goes first, with 3 of 3 steps. A strikes b with: strike. b loses 2 of 5 hearts. b is pushed one tile.", Point(4));
        Assert.Equal(
            "A goes first, with 3 of 3 steps. A strikes b with: strike. b loses 2 of 5 hearts. b is pushed one tile. Press again to do it.", Press(4));
    }

    [Fact]
    public void ItSaysWhatAPushAgainstSomebodyCosts()
    {
        Press(0);
        Press(4);
        Press(4);

        // The turn of A is over by itself now, so only the others have to end theirs.
        EndTurn();
        Press(3);

        // Behind the one who is struck stands somebody else now.
        Assert.StartsWith("A goes first, with 1 of 3 steps. A strikes b with: strike. b loses 3 of 3 hearts. 1 of them for being pushed", Point(5));
        Assert.Contains("b is out.", Point(5));
    }

    [Fact]
    public void ItSaysWhenNothingIsLeftAndWhoCouldStillDoSomething()
    {
        Assert.Equal("1 can still do something. Press \"End turn\" again to end the turn.", Step(new CommanderInput { IsEndTurnPressed = true }));
        Step(new CommanderInput { IsBackPressed = true });
        Press(0);

        Press(1);

        Assert.StartsWith("A can strike nobody from here.", Point(1));
    }

    [Fact]
    public void ADifferentTextCanLeaveAValueOut()
    {
        Assert.Equal("3 hearts", OfferText.Fill("{count} hearts", ("count", 3), ("who", "A")));
    }

    private void EndTurn()
    {
        Side turn = commander.Battle.Turn;

        while (commander.Battle.Turn == turn)
        {
            Step(new CommanderInput { IsEndTurnPressed = true });
        }
    }

    private string Point(int column)
    {
        return Step(new CommanderInput { Tile = new GridPlace(column, 0) });
    }

    private string Press(int column)
    {
        return Step(new CommanderInput { Tile = new GridPlace(column, 0), IsChoosePressed = true });
    }

    private string Step(CommanderInput input)
    {
        commander.Step(input);
        return OfferText.Describe(commander, TestFiles.Game.Hud.Texts);
    }
}
