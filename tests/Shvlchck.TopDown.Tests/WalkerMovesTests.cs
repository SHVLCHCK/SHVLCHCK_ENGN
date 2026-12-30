// 261230_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.TopDown.Tests;

/// <summary>Everything that moves somebody and is not a player who steers.</summary>
public sealed class WalkerMovesTests
{
    private const float StepSeconds = 1f / TestWalk.StepsPerSecond;

    [Fact]
    public void SomeoneGoesToAPlaceAndStopsThere()
    {
        Walker walker = Create(new Vector2(3f, 3f));
        Vector2 goal = new(8.5f, 6.25f);
        float farthest = 0f;

        for (int step = 0; step < 120; step++)
        {
            walker.StepTo(goal);
            farthest = MathF.Max(farthest, walker.Feet.X);
        }

        Assert.InRange(Vector2.Distance(goal, walker.Feet), 0f, 2f * TileBox.SmallestMove);
        Assert.InRange(farthest, goal.X - 0.01f, goal.X + 0.02f);
        Assert.Equal(Facing.Right, walker.Facing);
    }

    [Fact]
    public void SomeoneIsPutSomewhereElseAndStandsThere()
    {
        Walker walker = Create(new Vector2(3f, 3f));

        for (int step = 0; step < 20; step++)
        {
            walker.Step(Vector2.UnitX);
        }

        walker.PlaceAt(new Vector2(12f, 9.5f));
        Assert.Equal((new Vector2(12f, 9.5f), walker.Feet), (walker.Feet, walker.PreviousFeet));
        Assert.Equal((Vector2.Zero, Facing.Right), (walker.Velocity, walker.Facing));
        Assert.True(walker.IsFree);

        walker.Step(Vector2.Zero);
        Assert.Equal(new Vector2(12f, 9.5f), walker.Feet);
        Assert.Throws<ArgumentException>(() => walker.PlaceAt(new Vector2(float.NaN, 0f)));
    }

    [Fact]
    public void SomeoneWhoIsBusyWalksWithoutTurning()
    {
        Walker walker = new(TestWalk.CreateField(20, 20), TestWalk.AtOnce, new Vector2(10f), TestWalk.StepsPerSecond);

        walker.StepWithoutTurning(Vector2.UnitX, speedShare: 0.5f);
        Assert.Equal((new Vector2(3f, 0f), Facing.Down), (walker.Velocity, walker.Facing));

        walker.StepWithoutTurning(Vector2.UnitX, speedShare: 0f);
        Assert.Equal(Vector2.Zero, walker.Velocity);
    }

    [Fact]
    public void AGlideHasItsOwnSpeedAndTellsHowFarItWent()
    {
        Walker walker = Create(new Vector2(15f, 10f));

        float way = walker.Glide(new Vector2(60f, 0f));
        Assert.Equal(60f * StepSeconds, way, tolerance: TileBox.SmallestMove);
        Assert.Equal(new Vector2(60f, 0f), walker.Velocity);

        // The wall of the field is at 20, and half of the box in front of it.
        for (int step = 0; step < 10; step++)
        {
            way = walker.Glide(new Vector2(60f, 0f));
        }

        Assert.Equal((0f, 20f - 0.3125f), (way, walker.Feet.X));
    }

    [Fact]
    public void MovingAsideStopsAtAWallAndChangesNothingElse()
    {
        Walker walker = Create(new Vector2(19.5f, 10f));
        walker.Step(Vector2.UnitY);
        (Vector2 Velocity, Facing Facing, Vector2 PreviousFeet) before = (walker.Velocity, walker.Facing, walker.PreviousFeet);
        float height = walker.Feet.Y;

        walker.MoveAside(new Vector2(1f, -0.25f));

        Assert.Equal(20f - 0.3125f, walker.Feet.X);
        Assert.Equal(height - 0.25f, walker.Feet.Y, tolerance: TileBox.SmallestMove);
        Assert.Equal(before, (walker.Velocity, walker.Facing, walker.PreviousFeet));
    }

    [Fact]
    public void SomeoneInAWallCannotMoveUntilItIsGone()
    {
        TileMap map = TestWalk.CreateField(6, 6);
        Walker walker = new(map, TestWalk.Usual, new Vector2(2.5f, 2.25f), TestWalk.StepsPerSecond);
        Assert.True(walker.IsFree);

        map.SetShape(2, 2, TileShape.Solid);
        Vector2 place = walker.Feet;
        walker.Step(Vector2.UnitX);
        Assert.False(walker.IsFree);
        Assert.Equal(place, walker.Feet);

        map.SetShape(2, 2, TileShape.Empty);
        walker.Step(Vector2.UnitX);
        Assert.NotEqual(place, walker.Feet);
    }

    [Theory]
    [InlineData(Facing.Down, 0f, -1f)]
    [InlineData(Facing.Up, 0f, 1f)]
    [InlineData(Facing.Left, -1f, 0f)]
    [InlineData(Facing.Right, 1f, 0f)]
    public void EverySideHasADirection(Facing facing, float x, float y)
    {
        Assert.Equal(new Vector2(x, y), facing.GetDirection());
    }

    [Fact]
    public void WhatMakesNoSenseIsReportedWithWhatToDo()
    {
        TileMap open = MapDrawing.Read("...", "...");
        TileMap closed = TestWalk.CreateField(3, 3);

        AssertMistake("Set its IsSolidAboveAndBelow to true first", () => new Walker(open, TestWalk.Usual, Vector2.One, 60));
        AssertMistake("LeanToTurn is 0", () => new Walker(closed, TestWalk.Usual with { LeanToTurn = 0f }, Vector2.One, 60));
        AssertMistake("TilesPerSecond is NaN", () => new Walker(closed, TestWalk.Usual with { TilesPerSecond = float.NaN }, Vector2.One, 60));
        AssertMistake("stepsPerSecond", () => new Walker(closed, TestWalk.Usual, Vector2.One, stepsPerSecond: 0));
        AssertMistake("steering is", () => Create(Vector2.One).Step(new Vector2(float.NaN, 0f)));
        AssertMistake("velocity is", () => Create(Vector2.One).Glide(new Vector2(0f, float.PositiveInfinity)));
    }

    private static void AssertMistake(string expected, Action create)
    {
        Assert.Contains(expected, Assert.ThrowsAny<ArgumentException>(create).Message, StringComparison.Ordinal);
    }

    private static Walker Create(Vector2 feet)
    {
        return new Walker(TestWalk.CreateField(20, 20), TestWalk.Usual, feet, TestWalk.StepsPerSecond);
    }
}
