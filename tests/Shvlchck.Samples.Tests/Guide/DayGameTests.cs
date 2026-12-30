// 261229_code
// 261229_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about a sky with a time of the day.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class DayGameTests : IDisposable
{
    private readonly GuideGameData folder = new("day-game", ("effects/weather-and-sky/whole-day.json", "effects/whole-day.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ADayGoesByInAMinuteAndFasterWithAButton()
    {
        using HeadlessGame<DayGame> game = HeadlessGame.Start(start => new DayGame(start), data: folder.Data);
        game.Play("wait 150 steps");
        Assert.Equal(7f, game.Game.Hours, 0.02f);
        Assert.Equal(1f, game.Game.FogStrength, 0.02f);

        game.Play("hold wait for 150 steps");
        Assert.Equal(17f, game.Game.Hours, 0.1f);
        Assert.Equal(0f, game.Game.FogStrength);
        Assert.False(game.Game.IsNight);

        game.Play("hold wait for 60 steps");
        Assert.True(game.Game.IsNight);
    }

    [Fact]
    public void TheSkyIsBrightByDayAndDarkAtNight()
    {
        using HeadlessGame<DayGame> game = HeadlessGame.Start(start => new DayGame(start), canTakeScreenshots: true, data: folder.Data);
        game.Play("wait 900 steps");
        float noon = FindBrightnessOfSky(game.TakeScreenshot());

        game.Play("wait 1800 steps");
        float midnight = FindBrightnessOfSky(game.TakeScreenshot());

        Assert.True(midnight < noon * 0.3f, $"The sky has {noon} at noon, and {midnight} at midnight.");
    }

    /// <summary>Gives the average of the upper quarter of the picture.</summary>
    private static float FindBrightnessOfSky(Image picture)
    {
        int rows = picture.Height / 4;
        float sum = 0f;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                sum += picture.GetPixel(x, y).Green;
            }
        }

        return sum / (rows * picture.Width);
    }
}
