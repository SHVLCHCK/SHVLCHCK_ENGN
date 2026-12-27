// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests;

public sealed class StateTextTests
{
    private static readonly HudStates Texts = TestFiles.Game.Hud.Texts.States;

    [Fact]
    public void EveryStateHasALineAndTheWorstOneAWord()
    {
        PieceState state = new() { TurnsDazed = 1, TurnsHeld = 1, StepsTaken = 2, CameUnseen = true };

        Assert.Equal(4, StateText.ListStates(state, Texts).Count());
        Assert.Contains("2 steps fewer", StateText.ListStates(state, Texts));
        Assert.Equal("dazed", StateText.FindShortState(state, Texts));
        Assert.Equal("stuck", StateText.FindShortState(state with { TurnsDazed = 0 }, Texts));
        Assert.Empty(StateText.ListStates(default, Texts));
        Assert.Null(StateText.FindShortState(default, Texts));
    }

    [Fact]
    public void ASpecialSaysWhenItCanBeUsedAgainAndHowOften()
    {
        SideView view = new(Create("ABCD.e", Feeder("A"), Whistler("B"), Digger("C"), Somebody("D"), Somebody("e")), Side.Villagers);
        SeenPiece whistler = view.FindPiece(1)!.Value;

        Assert.EndsWith(", 2 left", StateText.DescribeSpecial(view.FindPiece(0)!.Value, 1, Texts));
        Assert.DoesNotContain("again", StateText.DescribeSpecial(whistler, 1, Texts));
        Assert.EndsWith(
            ", again in round 3", StateText.DescribeSpecial(whistler with { State = whistler.State with { ReadyInRound = 3 } }, 2, Texts));
        Assert.Equal("none", StateText.DescribeSpecial(view.FindPiece(3)!.Value, 1, Texts));
    }

    [Fact]
    public void ATileSaysWhatIsSpecialAboutIt()
    {
        Commander commander = new(Create("A-^*..b", Somebody("A"), Somebody("b", steps: 0)), TestFiles.Game.Pointing.Confirm);
        commander.Step(new CommanderInput { IsDangerPressed = true });

        Assert.Equal(["A ditch. It ends every way."], List(commander, 1));
        Assert.Equal(["A heap. It takes 3 steps, and hides what is behind it."], List(commander, 2));
        Assert.Equal(["A hole. Raiders come out of it."], List(commander, 3));
        Assert.Equal(["Somebody can strike here in the next turn."], List(commander, 5));
    }

    private static IEnumerable<string> List(Commander commander, int column)
    {
        return StateText.ListAboutTile(commander, new GridPlace(column, 0), Texts);
    }
}
