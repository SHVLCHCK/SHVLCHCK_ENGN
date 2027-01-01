// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.Water;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Swims in the lake and watches the river with their real data.</summary>
public sealed class WaterTests
{
    [Fact]
    public void TheSwimmerStaysInTheLakeAndMakesRings()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/water");
        Lake lake = game.Get<WaterSpace>().Lake;
        game.Play("wait 30 steps");
        Assert.True(lake.Water.Rings!.IsCalm);

        game.Play("hold move-right for 30 steps");
        Assert.False(lake.Water.Rings.IsCalm);
        game.Play("hold move-right for 300 steps");
        Assert.InRange(lake.Swimmer.X, 0.4f, 1f);
    }

    [Fact]
    public void ASplashMakesRingsAndASound()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/water");
        Lake lake = game.Get<WaterSpace>().Lake;
        game.Play("press use\nwait 2 steps");

        Assert.False(lake.Water.Rings!.IsCalm);
        game.AssertPlayed("sounds/placeholder_jump.wav");
    }

    [Fact]
    public void RingsRunOnWhenTheWaterChanges()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/water");
        Lake lake = game.Get<WaterSpace>().Lake;
        string first = lake.Water.Name;
        game.Play("hold move-right for 30 steps\npress change\nwait 1 step");

        Assert.NotEqual(first, lake.Water.Name);
        Assert.False(lake.Water.Rings!.IsCalm);
        game.Play("press change\nwait 1 step\npress change\nwait 1 step");
        Assert.Equal(first, lake.Water.Name);
    }

    [Fact]
    public void TheRiverCarriesTheBlockDownTheWaterfallAndItBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/water");
        WaterSpace space = game.Get<WaterSpace>();
        Vector3 start = space.Drift;
        game.PlayUntil("wait 30 steps", () => space.Drift.Y < start.Y - 1.4f, mostTimes: 100);
        float below = space.Drift.Z;
        Assert.True(below > start.Z);
        game.PlayUntil("wait 30 steps", () => space.Drift.Z < below, mostTimes: 150);

        Assert.InRange(Vector3.Distance(start, space.Drift), 0f, 1f);
    }
}
