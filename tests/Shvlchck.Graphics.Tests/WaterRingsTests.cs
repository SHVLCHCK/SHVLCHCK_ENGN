// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class WaterRingsTests
{
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void ATouchPushesTheWaterDownAndTheRingRunsOutward()
    {
        WaterRings rings = CreatePool();

        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);

        Assert.InRange(rings.GetHeight(Vector2.Zero), -0.2f, -0.15f);
        Assert.Equal(0f, rings.GetHeight(new Vector2(1.5f, 0f)));

        // The ring runs 1.5 units in a second.
        Advance(rings, steps: 60);
        float highest = Enumerable.Range(0, 40).MaxBy(place => rings.GetHeight(new Vector2(place * 0.05f, 0f))) * 0.05f;
        Assert.InRange(highest, 1.1f, 1.9f);
    }

    [Fact]
    public void ItRunsAsFarInEachDirection()
    {
        WaterRings rings = CreatePool();
        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);

        Advance(rings, steps: 40);

        float right = rings.GetHeight(new Vector2(1.03f, 0.03f));
        Assert.NotEqual(0f, right);
        Assert.Equal(right, rings.GetHeight(new Vector2(-1.03f, 0.03f)), 0.0005f);
        Assert.Equal(right, rings.GetHeight(new Vector2(0.03f, 1.03f)), 0.0005f);
    }

    /// <summary>In a narrow pool the ring is back in the middle, where it is long gone without a shore.</summary>
    [Fact]
    public void RingsComeBackFromTheShore()
    {
        WaterRings narrow = CreatePool(place => MathF.Abs(place.X) < 1f);
        WaterRings wide = CreatePool();
        narrow.HalfSeconds = 10f;
        wide.HalfSeconds = 10f;
        narrow.Touch(Vector2.Zero, radius: 0.3f, depth: 0.2f);
        wide.Touch(Vector2.Zero, radius: 0.3f, depth: 0.2f);

        float highestInNarrow = 0f;
        float highestInWide = 0f;

        for (int step = 0; step < 110; step++)
        {
            narrow.Step(StepSeconds);
            wide.Step(StepSeconds);

            if (step > 60)
            {
                highestInNarrow = MathF.Max(highestInNarrow, MathF.Abs(narrow.GetHeight(Vector2.Zero)));
                highestInWide = MathF.Max(highestInWide, MathF.Abs(wide.GetHeight(Vector2.Zero)));
            }
        }

        Assert.True(highestInNarrow > highestInWide * 3f, $"{highestInNarrow} in the narrow pool, {highestInWide} in the wide one.");
        Assert.Equal(0f, narrow.GetHeight(new Vector2(1.2f, 0f)));
    }

    [Fact]
    public void ARingDoesNotGoThroughAWall()
    {
        WaterRings rings = CreatePool(place => MathF.Abs(place.X - 1f) > 0.1f);
        rings.Touch(Vector2.Zero, radius: 0.3f, depth: 0.2f);

        for (int step = 0; step < 200; step++)
        {
            rings.Step(StepSeconds);
            Assert.Equal(0f, rings.GetHeight(new Vector2(1.5f, 0f)));
        }
    }

    [Fact]
    public void TheWaterComesToRest()
    {
        WaterRings rings = CreatePool();
        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);
        Assert.False(rings.IsCalm);

        Advance(rings, steps: 20 * 60);

        Assert.True(rings.IsCalm);
        Assert.Equal(0f, rings.GetHeight(Vector2.Zero));
    }

    [Fact]
    public void TheyGetLowerAsFastAsTheGameSays()
    {
        float Measure(float halfSeconds)
        {
            WaterRings rings = CreatePool();
            rings.HalfSeconds = halfSeconds;
            rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);
            Advance(rings, steps: 60);
            return Enumerable.Range(0, 60).Max(place => MathF.Abs(rings.GetHeight(new Vector2(place * 0.05f, 0f))));
        }

        // After one second, half of the height is left, compared with rings that hardly get lower.
        Assert.InRange(Measure(1f) / Measure(1000f), 0.4f, 0.6f);
    }

    [Fact]
    public void TheyAreTheSameInEachRun()
    {
        WaterRings first = CreatePool();
        WaterRings second = CreatePool();

        foreach (WaterRings rings in new[] { first, second })
        {
            rings.Touch(new Vector2(0.3f, -0.4f), radius: 0.4f, depth: 0.2f);
            Advance(rings, steps: 20);
            rings.Touch(new Vector2(-1f, 0.7f), radius: 0.2f, depth: -0.1f);
            Advance(rings, steps: 50);
        }

        Assert.Equal(GetSlopes(first, blend: 0.3f), GetSlopes(second, blend: 0.3f));
    }

    /// <summary>Fast rings on small cells need several parts for each step. Otherwise they would grow without end.</summary>
    [Fact]
    public void FastRingsStayLow()
    {
        WaterRings rings = CreatePool();
        rings.Speed = 40f;
        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);

        for (int step = 0; step < 300; step++)
        {
            rings.Step(StepSeconds);
            Assert.InRange(rings.GetHeight(Vector2.Zero), -0.21f, 0.21f);
        }
    }

    /// <summary>In slow motion, a ring takes more steps for the same way, and looks nearly the same there.</summary>
    [Fact]
    public void InSlowMotionTheyLookTheSameButTakeLonger()
    {
        WaterRings usual = CreatePool();
        WaterRings slow = CreatePool();
        usual.Touch(Vector2.Zero, radius: 0.5f, depth: 0.2f);
        slow.Touch(Vector2.Zero, radius: 0.5f, depth: 0.2f);
        Advance(usual, steps: 60);
        Advance(slow, steps: 30);

        // It becomes slow on its way.
        for (int step = 0; step < 120; step++)
        {
            slow.Step(StepSeconds / 4f);
        }

        for (int place = 0; place < 50; place++)
        {
            Vector2 here = new(place * 0.05f, 0f);
            Assert.Equal(usual.GetHeight(here), slow.GetHeight(here), 0.01f);
        }
    }

    [Fact]
    public void WhileTheGameStandsStillTheyDoToo()
    {
        WaterRings rings = CreatePool();
        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);
        Advance(rings, steps: 20);
        HalfVector2[] before = GetSlopes(rings, blend: 1f);

        rings.Step(0f);

        Assert.Equal(before, GetSlopes(rings, blend: 1f));
        Assert.Equal(before, GetSlopes(rings, blend: 0f));
    }

    [Fact]
    public void ATouchOutsideOfTheWaterDoesNothing()
    {
        WaterRings rings = CreatePool(place => place.X < 0f);

        rings.Touch(new Vector2(1f, 0f), radius: 0.4f, depth: 0.2f);
        rings.Touch(new Vector2(900f, -900f), radius: 0.4f, depth: 0.2f);
        rings.Touch(new Vector2(-900f, 1e30f), radius: 0.4f, depth: 0.2f);

        Assert.True(rings.IsCalm);
        Assert.Equal(0f, rings.GetHeight(new Vector2(float.NaN, 0f)));
    }

    /// <summary>A drop that is smaller than a cell still makes a ring.</summary>
    [Fact]
    public void ASmallDropIsNotLost()
    {
        WaterRings rings = CreatePool();

        rings.Touch(new Vector2(0.05f, 0.05f), radius: 0.001f, depth: 0.05f);

        Assert.False(rings.IsCalm);
    }

    [Fact]
    public void ThePictureIsBetweenTheLastTwoSteps()
    {
        WaterRings rings = CreatePool();
        rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);
        Advance(rings, steps: 9);
        HalfVector2[] before = GetSlopes(rings, blend: 1f);
        rings.Step(StepSeconds);
        HalfVector2[] after = GetSlopes(rings, blend: 1f);
        HalfVector2[] between = GetSlopes(rings, blend: 0.5f);

        for (int index = 0; index < before.Length; index++)
        {
            Assert.Equal(((float)before[index].X + (float)after[index].X) / 2f, (float)between[index].X, 0.001f);
        }

        Assert.Contains(between, slope => (float)slope.X > 0.02f);
    }

    [Fact]
    public void TheyMakeNoGarbage()
    {
        WaterRings rings = CreatePool();
        HalfVector2[] slopes = new HalfVector2[rings.Columns * rings.Rows];

        GarbageCheck.AssertMakesNone(() =>
        {
            rings.Touch(Vector2.Zero, radius: 0.4f, depth: 0.2f);
            rings.Step(StepSeconds);
            rings.WriteSlopes(slopes, blend: 0.5f);
        });
    }

    [Fact]
    public void AGridThatIsTooFineIsRefused()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => new WaterRings(Vector2.Zero, new Vector2(100f), cellSize: 0.1f, _ => true));

        Assert.Contains("at most 512. Choose larger cells.", error.Message, StringComparison.Ordinal);
    }

    private static WaterRings CreatePool(Func<Vector2, bool>? isWater = null)
    {
        return new WaterRings(new Vector2(-4f), new Vector2(8f), cellSize: 0.05f, isWater ?? (_ => true));
    }

    private static void Advance(WaterRings rings, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            rings.Step(StepSeconds);
        }
    }

    private static HalfVector2[] GetSlopes(WaterRings rings, float blend)
    {
        HalfVector2[] slopes = new HalfVector2[rings.Columns * rings.Rows];
        rings.WriteSlopes(slopes, blend);
        return slopes;
    }
}
