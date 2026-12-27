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

    [Theory]
    [InlineData("A.-.b", "A runs into the ditch, does not reach b and is dazed.")]
    [InlineData("A.^.b", "A runs against the heap and flattens it, does not reach b and is dazed.")]
    [InlineData("A.~.b", "A runs against something solid, does not reach b and is dazed.")]
    [InlineData("A..b-", "A runs to b. A strikes b with: strike. b loses 2 of 5 hearts. b is pushed into the ditch, and can only strike in the next turn.")]
    public void ItSaysWhatStopsAChargeAndWhereSomebodyIsPushed(string drawing, string text)
    {
        Commander charging = Start(Create(drawing, Charger("A") with { Steps = 0 }, Somebody("b")));
        Press(charging, 0);

        Assert.Equal(text, Point(charging, drawing.IndexOf('b', StringComparison.Ordinal)));
    }

    [Fact]
    public void ItSaysWhatBeesDoAndThatADazedOneLosesMore()
    {
        Battle battle = Create("A..b", Thrower("A", stepsTaken: 2), Somebody("b"));
        battle.Change(1, battle.GetPiece(1) with { TurnsDazed = 1 });
        Commander throwing = Start(battle);
        Press(throwing, 0);

        string text = Point(throwing, 3);

        Assert.Contains("1 of them because b is dazed.", text);
        Assert.Contains("b has 2 steps fewer in the next turn.", text);
    }

    [Fact]
    public void ItLeadsThroughDigging()
    {
        Commander digging = Start(Create(".A*b", Digger("A"), Somebody("b")));
        Press(digging, 1);

        Assert.StartsWith("A: choose an orange tile to dig up.", Step(digging, new CommanderInput { IsSpecialPressed = true }));
        Assert.Equal("Dig up this tile. Then choose where the earth goes.", Point(digging, 0));
        Assert.Equal("A: choose an orange tile for the earth.", Press(digging, 0));
        Assert.Equal("A digs. The tile becomes a ditch, and the one for the earth a heap. The hole is closed for good.", Point(digging, 2));
    }

    [Fact]
    public void ItSaysWhomACakeAndAWhistleHelp()
    {
        Battle battle = Create("ABC.d", Feeder("A"), Whistler("B"), Somebody("C"), Somebody("d"));
        battle.TakeHearts(1, 1);
        Commander helping = Start(battle);
        Press(helping, 0);
        Step(helping, new CommanderInput { IsSpecialPressed = true });
        Assert.StartsWith("A gives B 1 hearts back.", Point(helping, 1));
        Press(helping, 1);
        Press(helping, 1);

        Press(helping, 1);
        Step(helping, new CommanderInput { IsSpecialPressed = true });

        Assert.Equal("B whistles, and A can go and do something once more.", Point(helping, 0));
    }

    [Fact]
    public void ItWarnsBeforeAWayThatUncoversSomething()
    {
        Commander going = Start(CreateHidden("A.......b", Somebody("A", sight: 4), Somebody("b")));
        Press(going, 0);

        Assert.Equal("A goes there with 1 of 3 steps. It uncovers something, so it cannot be taken back.", Point(going, 1));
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
        return Point(commander, column);
    }

    private string Press(int column)
    {
        return Press(commander, column);
    }

    private string Step(CommanderInput input)
    {
        return Step(commander, input);
    }

    private static Commander Start(Battle battle)
    {
        return new Commander(battle, TestFiles.Game.Pointing.Confirm);
    }

    private static string Point(Commander commander, int column)
    {
        return Step(commander, new CommanderInput { Tile = new GridPlace(column, 0) });
    }

    private static string Press(Commander commander, int column)
    {
        return Step(commander, new CommanderInput { Tile = new GridPlace(column, 0), IsChoosePressed = true });
    }

    private static string Step(Commander commander, CommanderInput input)
    {
        commander.Step(input);
        return OfferText.Describe(commander, TestFiles.Game.Hud.Texts);
    }
}
