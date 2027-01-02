// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Lets days and weathers go by with the real data.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SkyTests
{
    [Fact]
    public void TheKeyMakesTheDayGoByFaster()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/sky-and-weather");
        SkySpace space = game.Get<SkySpace>();
        float start = space.Day.Hours;
        game.Play("wait 60 steps");
        float usual = space.Day.Hours - start;
        game.Play("hold use for 60 steps");

        Assert.True(usual > 0f);
        Assert.InRange((space.Day.Hours - start - usual) / usual, 5f, 7f);
    }

    /// <summary>Rain makes the ground wet, snow makes it white, and a clear day lets both go away.</summary>
    [Fact]
    public void EachWeatherLeavesSomethingOnTheGround()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/sky-and-weather");
        ChangingWeather weather = game.Get<SkySpace>().Weather;
        game.Play("press change\nwait 600 steps");
        Assert.Equal(1f, weather.Share);
        Assert.True(weather.Wetness > 0.5f, $"{weather.Wetness}");

        // The rain first goes away, and then it snows.
        game.Play("press change\nwait 60 steps");
        Assert.InRange(weather.Share, 0.1f, 0.9f);
        Assert.Equal(0f, weather.SnowCover);
        game.Play("wait 900 steps");
        float snow = weather.SnowCover;
        Assert.True(snow > 0.3f, $"{snow}");

        game.Play("press change\nwait 1500 steps");
        Assert.Equal(0, weather.Chosen);
        Assert.Equal(0f, weather.Share);
        Assert.True(weather.SnowCover < snow * 0.5f, $"{weather.SnowCover}");
    }

    [Fact]
    public void FeetLeavePrintsOnlyWhileThePlayerWalks()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/sky-and-weather");
        SkySpace space = game.Get<SkySpace>();
        game.Play("wait 60 steps");
        Assert.Equal(0, space.FootprintCount);
        game.Play("hold move-down for 30 steps");
        Assert.InRange(space.FootprintCount, 2, 8);
    }

    [Fact]
    public void TheNightIsDarkerThanTheDay()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/sky-and-weather", canTakeScreenshots: true);
            SkySpace space = game.Get<SkySpace>();
            float day = PictureComparison.MeasureBrightness(game.TakeScreenshot());
            game.PlayUntil("hold use for 10 steps", () => space.Day.Hours is > 0f and < 1f);
            Image picture = game.TakeScreenshot();
            float night = PictureComparison.MeasureBrightness(picture);

            Assert.True(night < day * 0.6f, $"By day, the picture is {day} bright, and at night {night}.");
            return picture;
        });
    }
}
