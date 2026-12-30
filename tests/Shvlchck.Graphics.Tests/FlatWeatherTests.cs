// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class FlatWeatherTests
{
    private const float Step = 1f / 60f;

    private static readonly Vector2 View = new(20f, 11f);

    [Theory]
    [InlineData(FallingKind.Rain, 0f)]
    [InlineData(FallingKind.Rain, 12f)]
    [InlineData(FallingKind.Snow, 8f)]
    [InlineData(FallingKind.Hail, 3f)]
    public void EverythingLandsOnTheLedgeAndNothingBesideIt(FallingKind kind, float windSpeed)
    {
        FlatWeather flat = Create(kind, windSpeed);
        flat.SetLedges([new Ledge(-4f, 3f, 1f), new Ledge(-10f, 10f, -3f) { Thickness = 2f }]);
        long landed = 0;

        for (int step = 0; step < 900; step++)
        {
            StepOnce(flat, Vector2.Zero);

            if (flat.LandedCount == landed)
            {
                continue;
            }

            landed = flat.LandedCount;
            Vector2 place = flat.LastLanding!.Value;
            bool isOnUpper = place.Y == 1f && place.X is >= -4f and <= 3f;
            bool isOnLower = place.Y == -3f && place.X is >= -10f and <= 10f;
            Assert.True(isOnUpper || isOnLower, $"Something landed at {place}, where no ledge is.");
        }

        Assert.True(landed > 100, $"Only {landed} landed.");
    }

    [Fact]
    public void UnderARoofItStaysDry()
    {
        FlatWeather flat = Create(FallingKind.Rain, 0f);
        flat.SetLedges([new Ledge(-50f, 50f, 3f), new Ledge(-50f, 50f, -3f)]);

        for (int step = 0; step < 600; step++)
        {
            StepOnce(flat, Vector2.Zero);
            Assert.True(flat.LastLanding is null || flat.LastLanding.Value.Y == 3f, "It rained through the roof.");
        }
    }

    [Fact]
    public void RainMovesTheWaterAndSnowDoesNot()
    {
        WaterLine rained = new(-5f, 5f, -2f);
        WaterLine snowed = new(-5f, 5f, -2f);
        FlatWeather rain = Create(FallingKind.Rain, 0f);
        FlatWeather snow = Create(FallingKind.Snow, 0f);
        rain.AddWater(rained);
        rain.AddWater(rained);
        snow.AddWater(snowed);

        for (int step = 0; step < 300; step++)
        {
            rained.Step(Step);
            snowed.Step(Step);
            StepOnce(rain, Vector2.Zero);
            StepOnce(snow, Vector2.Zero);
        }

        Assert.False(rained.IsAtRest);
        Assert.True(snowed.IsAtRest);
        Assert.True(snow.LandedCount > 0);
    }

    [Fact]
    public void SnowLiesOnlyWhereNoOtherLedgeIsAbove()
    {
        FlatWeather flat = Create(FallingKind.Snow, 0f);

        flat.SetLedges([new Ledge(0f, 10f, 0f), new Ledge(3f, 5f, 4f), new Ledge(8f, 12f, 2f)]);

        Assert.Equal(
            [(0f, 3f, 0f), (3f, 5f, 4f), (5f, 8f, 0f), (8f, 12f, 2f)],
            flat.OpenLedges.ToArray().Select(ledge => (ledge.Left, ledge.Right, ledge.Height)).Order());
    }

    [Fact]
    public void TheSameStepsGiveTheSameWeather()
    {
        FlatWeather first = Create(FallingKind.Snow, 4f);
        FlatWeather second = Create(FallingKind.Snow, 4f);
        Ledge[] ledges = [new Ledge(-10f, 10f, -2f)];
        first.SetLedges(ledges);
        second.SetLedges(ledges);

        for (int step = 0; step < 500; step++)
        {
            StepOnce(first, new Vector2(step * 0.05f, 0f));
            StepOnce(second, new Vector2(step * 0.05f, 0f));
        }

        Assert.Equal(first.LandedCount, second.LandedCount);
        Assert.Equal(first.LastLanding, second.LastLanding);
    }

    [Fact]
    public void ItMakesNoGarbage()
    {
        FlatWeather flat = Create(FallingKind.Rain, 5f);
        WaterLine line = new(-3f, 3f, -2f);
        flat.AddWater(line);
        flat.SetLedges([new Ledge(-10f, -3f, -1f), new Ledge(3f, 10f, 1f)]);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 200; step++)
            {
                StepOnce(flat, new Vector2(step * 0.1f, 0f));
            }
        });
    }

    [Fact]
    public void SolidTilesBecomeLedges()
    {
        bool[,] isSolid = { { true, false, false }, { true, true, false }, { true, true, false }, { true, false, false } };

        IReadOnlyList<Ledge> found = Ledge.FindInTiles(4, 3, (column, row) => isSolid[column, row], left: 10f, bottom: 5f, tileSize: 2f);

        Assert.Equal(
            [
                new Ledge(10f, 12f, 7f) { Thickness = 2f }, new Ledge(16f, 18f, 7f) { Thickness = 2f }, new Ledge(12f, 16f, 9f) { Thickness = 2f },
            ],
            found);
    }

    [Fact]
    public void ImpossibleValuesAreExplained()
    {
        FlatWeather flat = Create(FallingKind.Rain, 0f);
        Assert.Contains("512", Assert.Throws<ArgumentException>(() => flat.SetLedges(new Ledge[513])).Message, StringComparison.Ordinal);
        Assert.Contains("right end", Assert.Throws<ArgumentException>(() => flat.SetLedges([new Ledge(2f, 1f, 0f)])).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => flat.Fog = 2f);
        Assert.Throws<ArgumentOutOfRangeException>(() => flat.Step(Step, Vector2.Zero, Vector2.Zero));
        Assert.Throws<ArgumentNullException>(() => new FlatWeather(null!));
    }

    private static FlatWeather Create(FallingKind kind, float windSpeed)
    {
        return new FlatWeather(new Weather { Kind = kind, Amount = 1f, Wind = new Wind { Speed = windSpeed } });
    }

    private static void StepOnce(FlatWeather flat, Vector2 center)
    {
        flat.Weather.Wind!.Step(Step);
        flat.Weather.Step(Step);
        flat.Step(Step, center, View);
    }
}
