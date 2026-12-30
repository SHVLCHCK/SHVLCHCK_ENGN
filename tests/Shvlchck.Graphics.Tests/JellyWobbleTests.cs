// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class JellyWobbleTests
{
    private const float Step = 1f / 60f;

    [Fact]
    public void ItGetsFlatWhenItLandsAndThenLong()
    {
        JellyWobble wobble = new();
        wobble.Land(6f);

        float least = 0f;
        float most = 0f;

        for (int step = 0; step < 60; step++)
        {
            wobble.Step(Step);
            least = MathF.Min(least, wobble.Stretch);
            most = MathF.Max(most, wobble.Stretch);
        }

        Assert.InRange(least, -0.4f, -0.1f);
        Assert.InRange(most, 0.05f, -least);
        Assert.Equal(0f, wobble.Lean);
    }

    [Fact]
    public void APushLeansAndAHitBends()
    {
        JellyWobble pushed = new();
        JellyWobble hit = new();
        pushed.Push(4f);
        hit.Hit(new Vector2(-4f, 0f));

        pushed.Step(Step);
        hit.Step(Step);

        Assert.True(pushed.Lean > 0f && pushed.Lean > pushed.Bend);
        Assert.True(hit.Bend < 0f && hit.Bend < hit.Lean);
    }

    [Theory]
    [InlineData(0.2f, 10f, 1f / 60f)]
    [InlineData(12f, 0.05f, 1f / 60f)]
    [InlineData(12f, 10f, 0.5f)]
    public void ItNeverFliesApartAndComesToRest(float swings, float halfSeconds, float stepSeconds)
    {
        JellyWobble wobble = new() { SwingsPerSecond = swings, HalfSeconds = halfSeconds, Softness = 3f };

        for (int hit = 0; hit < 50; hit++)
        {
            wobble.Land(100f);
            wobble.Hit(new Vector2(90f, -40f));
            wobble.Step(stepSeconds);
            Assert.InRange(wobble.Stretch, -0.45f, 0.45f);
            Assert.InRange(wobble.Bend, -0.45f, 0.45f);
        }

        for (float time = 0f; time < halfSeconds * 14f; time += stepSeconds)
        {
            wobble.Step(stepSeconds);
        }

        Assert.True(wobble.IsAtRest);
    }

    [Fact]
    public void WithoutSoftnessItNeverMoves()
    {
        JellyWobble wobble = new() { Softness = 0f };
        wobble.Land(10f);
        Assert.True(wobble.IsAtRest);
    }

    [Fact]
    public void ItHoldsItsPicturesAndMakesNoGarbage()
    {
        JellyWobble wobble = new() { PicturesPerSecond = 12f };
        wobble.Land(6f);
        int changes = 0;
        Vector3 before = default;

        for (int step = 0; step < 60; step++)
        {
            wobble.Step(Step);
            changes += wobble.FindShown(0.3f) != before ? 1 : 0;
            before = wobble.FindShown(0.7f);
        }

        Assert.InRange(changes, 10, 12);
        GarbageCheck.AssertMakesNone(() =>
        {
            wobble.Land(5f);
            wobble.Step(Step);
        });
    }

    [Fact]
    public void ImpossibleValuesAreRefused()
    {
        JellyWobble wobble = new();
        Assert.Throws<ArgumentOutOfRangeException>(() => wobble.SwingsPerSecond = 13f);
        Assert.Throws<ArgumentOutOfRangeException>(() => wobble.HalfSeconds = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => wobble.Land(-1f));
        Assert.Throws<ArgumentException>(() => wobble.Push(float.NaN));
    }
}
