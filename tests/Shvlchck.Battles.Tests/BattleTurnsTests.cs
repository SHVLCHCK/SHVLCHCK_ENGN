// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles.Tests;

/// <summary>A player and the computer take turns, while a picture shows what happened.</summary>
public sealed class BattleTurnsTests
{
    private const float StepSeconds = 1f / 60f;
    private static readonly GridPointerSettings Pointing = new() { SecondsBeforeRepeat = 0.3f, SecondsBetweenRepeats = 0.1f };
    private static readonly BattleChooserInput EndTurn = new() { EndsTurn = true };

    [Fact]
    public void TheComputerPlaysItsTurnOneCommandAfterTheOther()
    {
        BattleTurns turns = Create("S....\n.....\n....r");
        turns.Step(EndTurn, StepSeconds, isShowing: false);
        Assert.Equal((BattleSide.Enemies, 1), (turns.Battle.Turn, turns.DoneCount));
        Assert.NotEmpty(turns.Events);

        for (int step = 0; step < 1000 && turns.Battle.Turn == BattleSide.Enemies; step++)
        {
            int before = turns.DoneCount;
            turns.Step(default, StepSeconds, isShowing: false);
            Assert.InRange(turns.DoneCount - before, 0, 1);
        }

        Assert.Equal((BattleSide.Heroes, 2), (turns.Battle.Turn, turns.Battle.Round));
    }

    [Fact]
    public void NothingNewHappensWhileThePictureShowsSomething()
    {
        BattleTurns turns = Create("S....\n.....\n....r");
        turns.Step(EndTurn, StepSeconds, isShowing: true);
        Assert.Equal((BattleSide.Heroes, 0), (turns.Battle.Turn, turns.DoneCount));

        turns.Step(EndTurn, StepSeconds, isShowing: false);

        for (int step = 0; step < 1000; step++)
        {
            turns.Step(default, StepSeconds, isShowing: true);
            Assert.Empty(turns.Events);
        }

        // It has thought meanwhile, so it goes on at once.
        Assert.Equal((1, false), (turns.DoneCount, turns.IsThinking));
        turns.Step(default, StepSeconds, isShowing: false);
        Assert.Equal(2, turns.DoneCount);
    }

    [Fact]
    public void TheWayOfWhoeverWentHasBothEnds()
    {
        BattleTurns turns = Create("S....\n.....\n....r");
        turns.Step(EndTurn, StepSeconds, isShowing: false);

        for (int step = 0; step < 1000 && turns.Way.Count == 0; step++)
        {
            turns.Step(default, StepSeconds, isShowing: false);
        }

        Assert.Equal((new GridPlace(4, 0), turns.Battle.Find("rat").Area.Place), (turns.Way[0], turns.Way[^1]));
    }

    [Fact]
    public void ItIsOverAfterTheLastCommand()
    {
        BattleTurns turns = Create("Sr");
        Assert.False(turns.AreOver);
        turns.Battle.Act("smith", "hammer", "rat");

        Assert.True(turns.AreOver);
        turns.Step(EndTurn, StepSeconds, isShowing: false);
        Assert.Equal(0, turns.DoneCount);
    }

    private static BattleTurns Create(string drawing)
    {
        return new BattleTurns(TestBattle.Draw(drawing), Pointing, new RandomNumbers(1));
    }
}
