// 270101_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class SmoothedPoseTests
{
    private const int StepsPerSecond = 120;
    private const float SecondsBehind = 0.1f;

    private static readonly Pose Start = new(Vector3.Zero, Quaternion.Identity, Scale: 1f);
    private static readonly Pose Right = new(new Vector3(6f, 0f, 0f), Quaternion.Identity, Scale: 0.5f);
    private static readonly Pose Back = new(new Vector3(0f, 0f, -6f), Quaternion.Identity, Scale: 1f);

    [Fact]
    public void ItTurnsAroundOnTheWayWithoutAJerk()
    {
        SmoothedPose thing = new(Start, secondsBehind: 0.4f, StepsPerSecond);

        for (int step = 0; step < 60; step++)
        {
            thing.StepTo(Right);
        }

        float speed = thing.Velocity.X;
        thing.StepTo(Back);

        // It still goes on for a moment, only slower.
        Assert.True(speed > 3f);
        Assert.InRange(thing.Velocity.X, 0.7f * speed, speed);

        for (int step = 0; step < 600; step++)
        {
            thing.StepTo(Back);
        }

        Assert.True(thing.IsAtGoal);
        Assert.True(thing.IsNear(Back, 0.01f));
    }

    [Fact]
    public void WithoutATimeItIsThereAtOnceAlsoWhenItWaits()
    {
        SmoothedPose thing = new(Start, secondsBehind: 0f, StepsPerSecond);
        thing.Wait(seconds: 5f);

        thing.StepTo(Right.TurnOver(), hop: 3f);

        Assert.True(thing.IsNear(Right.TurnOver(), 0.0001f));
        Assert.True(thing.IsAtGoal);
        Assert.False(thing.IsWaiting);
    }

    [Fact]
    public void ItWaitsAsLongAsItWasTold()
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);
        thing.Wait(seconds: 0.5f);

        for (int step = 0; step < 55; step++)
        {
            thing.StepTo(Right);
        }

        Assert.Equal((Start, true, false), (thing.Value, thing.IsWaiting, thing.IsAtGoal));

        for (int step = 0; step < 10; step++)
        {
            thing.StepTo(Right);
        }

        Assert.False(thing.IsWaiting);
        Assert.True(thing.Value.Position.X > 0f);
    }

    [Theory]
    [InlineData(0f, 0f, 0.001f)]
    [InlineData(0.3f, 0.3f, 1.8f)]
    public void AHopGoesUpAndComesDownAgain(float hop, float leastHeight, float mostHeight)
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);
        float highest = 0f;

        for (int step = 0; step < 240; step++)
        {
            thing.StepTo(Right, hop);
            highest = MathF.Max(highest, thing.Value.Position.Y);
        }

        Assert.InRange(highest, leastHeight, mostHeight);
        Assert.Equal(0f, thing.Value.Position.Y, 0.01f);
    }

    [Fact]
    public void ItTurnsOverWithEvenlyLongAxes()
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);
        Pose goal = Start.TurnOver();
        bool wasUpright = false;

        for (int step = 0; step < 240; step++)
        {
            thing.StepTo(goal);
            Vector3 up = Vector3.Transform(Vector3.UnitY, thing.Value.Rotation);
            Assert.Equal(1f, up.Length(), 0.001f);
            wasUpright |= MathF.Abs(up.Y) < 0.3f;
        }

        Assert.True(wasUpright);
        Assert.Equal(-1f, Vector3.Transform(Vector3.UnitY, thing.Value.Rotation).Y, 0.001f);
    }

    [Fact]
    public void ThePictureIsBetweenTheLastTwoSteps()
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);
        thing.StepTo(Right);
        thing.StepTo(Right);
        float before = thing.GetBetween(0f).Position.X;
        float after = thing.GetBetween(1f).Position.X;

        Assert.True(before < after);
        Assert.Equal(thing.Value.Position.X, after, 0.0001f);
        Assert.Equal((before + after) / 2f, thing.GetBetween(0.5f).Position.X, 0.0001f);
    }

    [Fact]
    public void TheSideThatGoesFirstComesUp()
    {
        Pose leaning = Start.LeanBack(new Vector3(5f, 0f, 0f), degreesOfOne: 2f, mostDegrees: 24f);
        Pose most = Start.LeanBack(new Vector3(0f, 0f, 500f), degreesOfOne: 2f, mostDegrees: 24f);

        Assert.Equal(MathF.Sin(float.DegreesToRadians(10f)), leaning.FindPlace(Vector3.UnitX).Y, 0.001f);
        Assert.Equal(MathF.Sin(float.DegreesToRadians(24f)), most.FindPlace(Vector3.UnitZ).Y, 0.001f);
        Assert.Equal(Start, Start.LeanBack(new Vector3(0f, 9f, 0f), degreesOfOne: 2f, mostDegrees: 24f));
    }

    [Fact]
    public void TheTimeCanChangeOnTheWay()
    {
        SmoothedPose slow = new(Start, secondsBehind: 0.5f, StepsPerSecond);
        SmoothedPose hurrying = new(Start, secondsBehind: 0.5f, StepsPerSecond);

        for (int step = 0; step < 60; step++)
        {
            hurrying.SecondsBehind = step < 30 ? 0.5f : 0.05f;
            slow.StepTo(Right.TurnOver());
            hurrying.StepTo(Right.TurnOver());
        }

        Assert.Equal(0.05f, hurrying.SecondsBehind);
        Assert.True(hurrying.IsNear(Right.TurnOver(), 0.1f));
        Assert.False(slow.IsNear(Right.TurnOver(), 0.1f));
    }

    [Fact]
    public void ATurnGoesTheShorterWay()
    {
        Quaternion goal = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f);
        SmoothedTurn turn = new(Quaternion.Identity, SecondsBehind, StepsPerSecond);

        // The same rotation, written the other way around.
        turn.StepTo(Quaternion.Negate(goal));
        Assert.InRange(Vector3.Transform(Vector3.UnitX, turn.Value).X, 0.9f, 1f);

        for (int step = 0; step < 240; step++)
        {
            turn.StepTo(Quaternion.Negate(goal));
        }

        Assert.Equal(1f, MathF.Abs(Quaternion.Dot(goal, turn.Value)), 0.0001f);
    }

    [Fact]
    public void WhatWouldMakeAThingVanishIsRefused()
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);

        Assert.Contains("Rotation", Assert.Throws<ArgumentException>(() => thing.StepTo(default)).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => thing.JumpTo(Start with { Scale = float.NaN }));
        Assert.Throws<ArgumentException>(() => thing.StepTo(Start with { Position = new Vector3(float.PositiveInfinity, 0f, 0f) }));
        Assert.Throws<ArgumentException>(() => thing.StepTo(Start, hop: float.NaN));
        Assert.Throws<ArgumentException>(() => new SmoothedTurn(default, SecondsBehind, StepsPerSecond));
        Assert.Throws<ArgumentOutOfRangeException>(() => thing.Wait(-1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => thing.SecondsBehind = -1f);
        Assert.Throws<ArgumentOutOfRangeException>(() => new SmoothedPose(Start, SecondsBehind, stepsPerSecond: 0));
        Assert.Equal(Start, thing.Value);
    }

    [Fact]
    public void MovingMakesNoGarbage()
    {
        SmoothedPose thing = new(Start, SecondsBehind, StepsPerSecond);

        GarbageCheck.AssertMakesNone(() =>
        {
            thing.StepTo(Right.TurnOver(), hop: 0.2f);
            _ = thing.GetBetween(0.5f);
        });
    }
}
