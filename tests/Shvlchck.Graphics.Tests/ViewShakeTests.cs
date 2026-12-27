// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Tests;

/// <summary>A view that shakes for a moment.</summary>
public sealed class ViewShakeTests
{
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void WithoutAReasonNothingShakes()
    {
        ViewShake shake = new();
        shake.Step(StepSeconds);

        Assert.False(shake.IsShaking);
        Assert.Equal(Vector2.Zero, shake.GetOffset(0.5f));
    }

    [Fact]
    public void ItShakesLessAndLessAndThenStops()
    {
        ViewShake shake = new();
        shake.Begin(strength: 0.5f, seconds: 1f);

        float first = PlayAndFindLargest(shake, 30);
        float second = PlayAndFindLargest(shake, 29);

        Assert.InRange(first, 0.15f, 0.5f);
        Assert.InRange(second, 0.001f, 0.125f);
        Assert.True(shake.IsShaking);

        PlayAndFindLargest(shake, 2);
        Assert.False(shake.IsShaking);
        Assert.Equal(Vector2.Zero, shake.GetOffset(1f));
    }

    /// <summary>A view that only drifts to one side would look like a mistake.</summary>
    [Fact]
    public void ItSwingsToBothSides()
    {
        ViewShake shake = new();
        shake.Begin(strength: 1f, seconds: 1f);
        List<Vector2> offsets = [];

        for (int step = 0; step < 40; step++)
        {
            shake.Step(StepSeconds);
            offsets.Add(shake.GetOffset(1f));
        }

        Vector2 widest = offsets.MaxBy(offset => offset.Length());
        Assert.Contains(offsets, offset => Vector2.Dot(offset, widest) < -0.1f * widest.LengthSquared());
    }

    [Fact]
    public void ItMovesWithoutJumps()
    {
        ViewShake shake = new();
        shake.Begin(strength: 1f, seconds: 1f);
        Vector2 last = shake.GetOffset(1f);
        Assert.Equal(Vector2.Zero, last);

        for (int step = 0; step < 70; step++)
        {
            shake.Step(StepSeconds);
            Assert.InRange(Vector2.Distance(last, shake.GetOffset(0f)), 0f, 0.0001f);
            last = shake.GetOffset(1f);
        }
    }

    [Fact]
    public void AWeakShakeDoesNotEndAStrongOne()
    {
        ViewShake strong = new();
        ViewShake both = new();
        strong.Begin(strength: 1f, seconds: 1f);
        both.Begin(strength: 1f, seconds: 1f);

        both.Step(StepSeconds);
        strong.Step(StepSeconds);
        both.Begin(strength: 0.1f, seconds: 0.2f);

        Assert.Equal(strong.GetOffset(1f), both.GetOffset(1f));

        PlayAndFindLargest(both, 50);
        both.Begin(strength: 0.5f, seconds: 0.5f);
        Assert.True(PlayAndFindLargest(both, 20) > 0.1f);
    }

    [Fact]
    public void ItCanBeStopped()
    {
        ViewShake shake = new();
        shake.Begin(strength: 1f, seconds: 1f);
        PlayAndFindLargest(shake, 5);

        shake.Stop();

        Assert.False(shake.IsShaking);
        Assert.Equal(Vector2.Zero, shake.GetOffset(0.5f));
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        ViewShake shake = new();

        Assert.Throws<ArgumentOutOfRangeException>(() => shake.Begin(strength: -1f, seconds: 1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => shake.Begin(strength: 1f, seconds: 0f));
    }

    private static float PlayAndFindLargest(ViewShake shake, int steps)
    {
        float largest = 0f;

        for (int step = 0; step < steps; step++)
        {
            shake.Step(StepSeconds);
            largest = MathF.Max(largest, shake.GetOffset(1f).Length());
        }

        return largest;
    }
}
