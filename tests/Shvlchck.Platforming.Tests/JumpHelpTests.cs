// 270101_code
// 261230_documentation
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming.Tests;

/// <summary>Tries each help at the last moment in which it works, and one step or one subpixel later.</summary>
public sealed class JumpHelpTests
{
    private const float HalfWidth = 0.3125f;
    private const float Subpixel = TileBox.SmallestMove;

    private static readonly TileMap Cliff = MapDrawing.Read([.. Enumerable.Repeat("........", 6), "####....", "####....", "########"]);

    /// <summary>With 0.1 seconds there are 6 steps in which a jump still works.</summary>
    [Theory]
    [InlineData(0.1f, 1, true)]
    [InlineData(0.1f, 6, true)]
    [InlineData(0.1f, 7, false)]
    [InlineData(0f, 1, false)]
    public void AJumpStillWorksShortlyAfterAnEdge(float seconds, int stepsAfterEdge, bool isJumpExpected)
    {
        PlatformerSettings feel = WithHelps(TestFeel.WithSpeed(3f), helps => helps with { SecondsToJumpAfterEdge = seconds });
        TestRunner runner = new(Cliff, feel, 3f, 3f);

        runner.HoldUntil(() => !runner.IsOnGround, direction: 1f);
        runner.Hold(stepsAfterEdge - 1);
        float heightBefore = runner.Feet.Y;
        runner.Hold(1, jump: true);

        Assert.Equal(isJumpExpected, runner.Speed.Y > 0f);

        if (isJumpExpected)
        {
            // It is a whole jump, from where the character is by then.
            runner.HoldUntil(() => runner.Speed.Y <= 0f, jump: true);
            Assert.Equal(heightBefore + feel.Jump.TilesHigh, runner.Feet.Y, 0.02f);
        }
    }

    /// <summary>The time after an edge is for walking off, and not for a second jump.</summary>
    [Fact]
    public void AJumpOffAnEdgeIsNotFollowedByAnother()
    {
        TestRunner runner = new(Cliff, TestFeel.WithSpeed(3f), 3f, 3f);

        runner.HoldUntil(() => !runner.IsOnGround, direction: 1f);
        runner.Hold(1, jump: true).Hold(1);
        float speed = runner.Speed.Y;
        runner.Hold(1, jump: true);

        Assert.True(runner.Speed.Y < speed);
    }

    /// <summary>With 0.15 seconds the button can go down 9 steps before the first one that begins on the ground.</summary>
    [Theory]
    [InlineData(0.15f, 9, true)]
    [InlineData(0.15f, 1, true)]
    [InlineData(0.15f, 10, false)]
    [InlineData(0f, 1, false)]
    [InlineData(0f, 0, true)]
    public void AJumpPressedShortlyBeforeLandingCounts(float seconds, int stepsBefore, bool isJumpExpected)
    {
        PlatformerSettings feel = WithHelps(TestFeel.Normal, helps => helps with { SecondsToJumpBeforeLanding = seconds });
        TestRunner measured = new(Cliff, feel, 2f, 7f);
        int stepsToGround = measured.HoldUntil(() => measured.IsOnGround);

        TestRunner runner = new(Cliff, feel, 2f, 7f);
        runner.Hold(stepsToGround - stepsBefore).Hold(1, jump: true).Hold(stepsBefore, jump: true);

        Assert.Equal(isJumpExpected, runner.Speed.Y > 0f);
    }

    /// <summary>Someone who taps before landing wants a low jump, and it does not matter that the button is up again by then.</summary>
    [Fact]
    public void ATapBeforeLandingMakesTheLowestJump()
    {
        TestRunner measured = new(Cliff, TestFeel.Normal, 2f, 7f);
        int stepsToGround = measured.HoldUntil(() => measured.IsOnGround);

        TestRunner runner = new(Cliff, TestFeel.Normal, 2f, 7f);
        runner.Hold(stepsToGround - 5).Hold(1, jump: true).Hold(5);
        Assert.True(runner.Speed.Y > 0f);
        runner.HoldUntil(() => runner.Speed.Y <= 0f);

        Assert.Equal(3f + TestFeel.Normal.Jump.ShortestTilesHigh, runner.Feet.Y, 0.02f);
    }

    /// <summary>The block is above the columns from 3 to 5, and the character stands under one of its ends.</summary>
    /// <param name="nudge">The nudge in the data.</param>
    /// <param name="overlap">How far the head is under the block.</param>
    /// <param name="passes">Whether the character gets past the block.</param>
    [Theory]
    [InlineData(0.25f, Subpixel, true)]
    [InlineData(0.25f, 0.25f, true)]
    [InlineData(0.25f, 0.25f + Subpixel, false)]
    [InlineData(0f, Subpixel, false)]
    public void AHeadThatOnlyJustHitsACornerSlipsPastIt(float nudge, float overlap, bool passes)
    {
        TileMap map = MapDrawing.Read([.. Enumerable.Repeat("........", 4), "...##...", "........", "........", "........", "########"]);
        PlatformerSettings feel = WithHelps(TestFeel.Normal, helps => helps with { CornerNudgeTiles = nudge });
        float left = 3f + overlap - HalfWidth;
        float right = 5f - overlap + HalfWidth;

        foreach ((float start, float beside) in new[] { (left, 3f - HalfWidth), (right, 5f + HalfWidth) })
        {
            TestRunner runner = new(map, feel, start, 1f);
            float highest = Jump(runner);

            Assert.Equal(passes ? beside : start, runner.Feet.X);
            Assert.Equal(passes ? 1f + feel.Jump.TilesHigh : 4f - feel.Box.TilesHigh, highest, 0.02f);
        }
    }

    /// <summary>Slipping back would only push the character under the block again.</summary>
    [Fact]
    public void ACharacterThatRunsSlipsOnlyForward()
    {
        TileMap map = MapDrawing.Read([.. Enumerable.Repeat("........", 4), "...##...", "........", "........", "........", "########"]);
        PlatformerSettings feel = WithHelps(TestFeel.WithSpeed(0.5f), helps => helps with { CornerNudgeTiles = 0.25f });

        TestRunner towardBlock = new(map, feel, 3.1f - HalfWidth, 1f);
        Assert.Equal(4f - feel.Box.TilesHigh, Jump(towardBlock, direction: 1f), 0.02f);

        TestRunner awayFromBlock = new(map, feel, 4.8f + HalfWidth, 1f);
        Assert.Equal(1f + feel.Jump.TilesHigh, Jump(awayFromBlock, direction: 1f), 0.02f);
    }

    /// <summary>Nothing may push the character into a wall that is right beside the corner.</summary>
    [Fact]
    public void ThereIsNoSlipWithoutRoom()
    {
        TileMap map = MapDrawing.Read("....", "....", "#...", "#.#.", "#.#.", "#.#.", "####");
        PlatformerSettings feel = TestFeel.Normal with { Box = new CharacterSize { TilesWide = 0.9f, TilesHigh = 1f } };
        TestRunner runner = new(map, feel, 1.5f, 1f);

        runner.Hold(1, jump: true).HoldUntil(() => runner.IsOnGround, jump: true);

        Assert.Equal((1.5f, 1f), (runner.Feet.X, runner.Feet.Y));
    }

    private static float Jump(TestRunner runner, float direction = 0f)
    {
        float highest = runner.Feet.Y;
        runner.Hold(1, direction, jump: true);

        while (runner.Speed.Y > 0f)
        {
            highest = Math.Max(highest, runner.Feet.Y);
            runner.Hold(1, direction, jump: true);
        }

        return Math.Max(highest, runner.Feet.Y);
    }

    private static PlatformerSettings WithHelps(PlatformerSettings feel, Func<JumpHelps, JumpHelps> change)
    {
        return feel with { Helps = change(feel.Helps) };
    }
}
