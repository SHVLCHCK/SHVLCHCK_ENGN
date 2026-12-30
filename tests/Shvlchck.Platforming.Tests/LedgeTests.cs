// 261230_code
// 261230_documentation
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming.Tests;

public sealed class LedgeTests
{
    private static readonly TileMap Shelves = MapDrawing.Read(
        "......",
        "......",
        "......",
        "......",
        "====..",
        "......",
        "......",
        "==##..",
        "......",
        "......",
        "######");

    [Fact]
    public void TheCharacterJumpsUpThroughALedgeAndStandsOnIt()
    {
        TestRunner runner = new(Shelves, TestFeel.Normal, 1f, 1f);

        runner.Hold(1, jump: true).HoldUntil(() => runner.IsOnGround, jump: true);
        Assert.Equal(4f, runner.Feet.Y);

        runner.Hold(1).Hold(1, jump: true).HoldUntil(() => runner.IsOnGround, jump: true);
        Assert.Equal(7f, runner.Feet.Y);
    }

    [Fact]
    public void DownAndJumpDropsToTheNextLedge()
    {
        TestRunner runner = new(Shelves, TestFeel.Normal, 1f, 7f);

        runner.Hold(1, jump: true, down: 1f);
        Assert.False(runner.IsOnGround);
        Assert.True(runner.Feet.Y < 7f);

        runner.HoldUntil(() => runner.IsOnGround, jump: true);
        Assert.Equal(4f, runner.Feet.Y);
    }

    /// <summary>The stick must point down far enough. Otherwise a run with the thumb a little too low would drop.</summary>
    [Theory]
    [InlineData(0.59f, false)]
    [InlineData(0.6f, true)]
    public void AStickThatPointsDownOnlyALittleJumps(float down, bool isDropExpected)
    {
        TestRunner runner = new(Shelves, TestFeel.Normal, 1f, 7f);

        runner.Hold(1, jump: true, down: down);

        Assert.Equal(isDropExpected, runner.Feet.Y < 7f);
    }

    [Fact]
    public void DownAndJumpOnSolidGroundIsAJump()
    {
        TestRunner onlyGround = new(Shelves, TestFeel.Normal, 3f, 4f);
        TestRunner halfOnLedge = new(Shelves, TestFeel.Normal, 1.9f, 4f);

        Assert.True(onlyGround.Hold(1, jump: true, down: 1f).Speed.Y > 0f);
        Assert.True(halfOnLedge.Hold(1, jump: true, down: 1f).Speed.Y > 0f);
    }

    [Fact]
    public void DownAloneDoesNothing()
    {
        TestRunner runner = new(Shelves, TestFeel.Normal, 1f, 7f);

        runner.Hold(60, down: 1f);

        Assert.Equal((7f, true), (runner.Feet.Y, runner.IsOnGround));
    }

    /// <summary>The time in which a jump still works after an edge must not turn a drop into a jump.</summary>
    [Fact]
    public void ThereIsNoJumpAfterADrop()
    {
        TestRunner runner = new(Shelves, TestFeel.Normal, 1f, 7f);

        runner.Hold(1, jump: true, down: 1f).Hold(1).Hold(1, jump: true);

        Assert.True(runner.Speed.Y < 0f);
    }
}
