// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;
using Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Draws places of the space Light and weather, and measures how bright the pictures are.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class PictureLightTests
{
    /// <summary>The same lamps light the street in 3D and the flat map, so both get darker without them.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutLampsThePictureIsDarker(bool isFlat)
    {
        using HeadlessGame<SpacesGame> game = StartWithPictures("light-and-weather/lamps-and-night");
        LampsSpace space = game.Get<LampsSpace>();
        game.Play(isFlat ? "press change\nwait 5 steps" : "wait 5 steps");
        Assert.Equal(isFlat, space.IsFlat);
        float bright = Measure(game.TakeScreenshot());

        game.Play("press use\nwait 5 steps");
        float dark = Measure(game.TakeScreenshot());

        Assert.True(dark < bright * 0.8f, $"With lamps, the picture is {bright} bright, and without them {dark}.");
    }

    [Fact]
    public void TheNightIsDarkerThanTheDay()
    {
        using HeadlessGame<SpacesGame> game = StartWithPictures("light-and-weather/sky-and-weather");
        SkySpace space = game.Get<SkySpace>();
        float day = Measure(game.TakeScreenshot());
        game.PlayUntil("hold use for 10 steps", () => space.Day.Hours is > 0f and < 1f);
        float night = Measure(game.TakeScreenshot());

        Assert.True(night < day * 0.6f, $"By day, the picture is {day} bright, and at night {night}.");
    }

    /// <summary>Starts a space that can draw, or skips the test where that is not possible.</summary>
    private static HeadlessGame<SpacesGame> StartWithPictures(string name)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return SpaceGames.Start(name, canTakeScreenshots: true);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    /// <summary>Looks at every tenth pixel between the texts at the top and at the bottom, which are as bright at night as by day.</summary>
    /// <returns>How bright the picture is on average, from 0 to 1.</returns>
    private static float Measure(Image picture)
    {
        const int Between = 10;
        int edge = (int)(picture.Height * 0.15f);
        IEnumerable<Color> colors =
            from row in Enumerable.Range(0, picture.Height / Between)
            from column in Enumerable.Range(0, picture.Width / Between)
            where row * Between > edge && row * Between < picture.Height - edge
            select picture.GetPixel(column * Between, row * Between);
        return colors.Average(color => (color.Red + color.Green + color.Blue) / 3f);
    }
}
