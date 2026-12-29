// 261229_code
// 261229_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class WaterLineTests
{
    private const float Step = 1f / 60f;

    [Fact]
    public void StillWaterStaysStill()
    {
        WaterLine line = new(0f, 10f, 2f);

        Run(line, 60);

        Assert.True(line.IsAtRest);
        Assert.Equal(2f, line.FindHeight(5f));
    }

    [Theory]
    [InlineData(2f)]
    [InlineData(20f)]
    [InlineData(500f)]
    public void ASplashNeverFliesApartAndComesToRest(float fallSpeed)
    {
        WaterLine line = new(0f, 10f, 0f);

        for (int splash = 0; splash < 20; splash++)
        {
            line.Splash(splash * 0.5f, 1f, fallSpeed);
            line.Step(Step);
            AssertIsLow(line);
        }

        for (int step = 0; step < 60 * 20; step++)
        {
            line.Step(Step);
            AssertIsLow(line);
        }

        Assert.True(line.IsAtRest);
        Assert.Equal(0f, line.FindHeight(3f));
    }

    [Theory]
    [InlineData(0.1f, 1f / 60f)]
    [InlineData(40f, 1f / 60f)]
    [InlineData(40f, 0.25f)]
    public void ItStaysCalmWithEverySpeedAndStep(float runSpeed, float stepSeconds)
    {
        WaterLine line = new(0f, 6f, 0f, spacing: 0.05f) { RunSpeed = runSpeed };
        line.Splash(3f, 1f, 30f);

        for (int step = 0; step < 400; step++)
        {
            line.Step(stepSeconds);
            AssertIsLow(line);
        }
    }

    [Fact]
    public void WavesRunAwayAndComeBackFromTheEnd()
    {
        WaterLine line = new(0f, 12f, 0f) { SplashHeight = 0f, HalfSeconds = 5f, RunSpeed = 4f };
        line.Splash(6f, 1f, 6f);

        // The end is 6 units away, so the wave needs about 1.5 seconds to it and as long again back to 9.
        Assert.InRange(FindHighest(line, 11.5f, 0.8f), 0f, 0.01f);
        Assert.True(FindHighest(line, 11.5f, 1.2f) > 0.04f);
        FindHighest(line, 9f, 0.05f);
        Assert.True(FindHighest(line, 9f, 0.7f) > 0.02f);
    }

    [Theory]
    [InlineData(5f)]
    [InlineData(10f)]
    [InlineData(14f)]
    public void ASplashIsAsHighAsTheFallWas(float fallSpeed)
    {
        WaterLine line = new(0f, 10f, 1f) { Gravity = 25f };
        float fall = fallSpeed * fallSpeed / (2f * 25f);
        line.Splash(5f, 1f, fallSpeed);

        Assert.Equal(fall, FindHighestDrop(line) - 1f, 0.02f);
    }

    [Fact]
    public void ALowerSplashAndTheHighestOneCount()
    {
        WaterLine half = new(0f, 10f, 0f) { SplashHeight = 0.5f };
        WaterLine limited = new(0f, 10f, 0f) { HighestSplash = 1.5f };
        WaterLine none = new(0f, 10f, 0f) { SplashHeight = 0f };
        half.Splash(5f, 1f, 10f);
        limited.Splash(5f, 1f, 40f);
        none.Splash(5f, 1f, 10f);

        Assert.Equal(1f, FindHighestDrop(half), 0.02f);
        Assert.Equal(1.5f, FindHighestDrop(limited), 0.03f);
        Assert.Equal(0, none.DropCount);
    }

    [Fact]
    public void BesideTheWaterNothingHappens()
    {
        WaterLine line = new(0f, 10f, 0f);

        line.Splash(-1f, 1f, 10f);
        line.Splash(11f, 1f, 10f);
        line.Push(-3f, 1f, 5f);

        Assert.True(line.IsAtRest);
    }

    [Fact]
    public void TheSameStepsGiveTheSameWater()
    {
        WaterLine first = CreateBusy();
        WaterLine second = CreateBusy();

        for (float place = 0f; place <= 10f; place += 0.1f)
        {
            Assert.Equal(first.FindHeight(place), second.FindHeight(place));
        }

        Assert.Equal(first.DropCount, second.DropCount);
    }

    [Fact]
    public void FewPicturesHoldStillAndChangeNothingElse()
    {
        WaterLine smooth = new(0f, 10f, 0f);
        WaterLine drawn = new(0f, 10f, 0f) { PicturesPerSecond = 10f };
        smooth.Splash(5f, 1f, 10f);
        drawn.Splash(5f, 1f, 10f);
        int changes = 0;
        float before = 0f;

        for (int step = 0; step < 60; step++)
        {
            smooth.Step(Step);
            drawn.Step(Step);
            float shown = drawn.FindShown(5.0, 0.5f).Height;
            changes += shown != before ? 1 : 0;
            before = shown;
            Assert.Equal(smooth.FindHeight(5f), drawn.FindHeight(5f));
        }

        Assert.InRange(changes, 8, 10);
    }

    [Fact]
    public void ItMakesNoGarbage()
    {
        WaterLine line = CreateBusy();

        GarbageCheck.AssertMakesNone(() =>
        {
            line.Splash(4f, 1f, 12f);
            Run(line, 120);
        });
    }

    [Fact]
    public void ImpossibleValuesAreExplained()
    {
        Assert.Throws<ArgumentException>(() => new WaterLine(3f, 3f, 0f));
        Assert.Contains("larger", Assert.Throws<ArgumentException>(() => new WaterLine(0f, 90_000f, 0f)).Message, StringComparison.Ordinal);
        WaterLine line = new(0f, 1f, 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => line.RunSpeed = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => line.Splash(0f, 1f, -1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => line.Step(-1f));
    }

    private static WaterLine CreateBusy()
    {
        WaterLine line = new(0f, 10f, 0f) { WaveHeight = 0.3f };
        line.Splash(3f, 1f, 12f);
        Run(line, 40);
        line.Splash(8f, 0.5f, 6f);
        Run(line, 20);
        return line;
    }

    private static void Run(WaterLine line, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            line.Step(Step);
        }
    }

    private static void AssertIsLow(WaterLine line)
    {
        for (float place = line.Left; place <= line.Right; place += 0.25f)
        {
            Assert.InRange(line.FindHeight(place), -line.HighestWave - 0.001f, line.HighestWave + 0.001f);
        }
    }

    private static float FindHighest(WaterLine line, float place, float seconds)
    {
        float highest = float.MinValue;

        for (float time = 0f; time < seconds; time += Step)
        {
            line.Step(Step);
            highest = MathF.Max(highest, line.FindHeight(place));
        }

        return highest;
    }

    private static float FindHighestDrop(WaterLine line)
    {
        float highest = float.MinValue;

        while (line.DropCount > 0)
        {
            line.Step(Step);

            for (int index = 0; index < WaterLine.MostDrops; index++)
            {
                highest = MathF.Max(highest, line.FindShownDrop(index, 1f)?.Place.Y ?? float.MinValue);
            }
        }

        return highest;
    }
}
