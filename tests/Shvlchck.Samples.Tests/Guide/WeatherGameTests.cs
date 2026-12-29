// 261229_code
// 261229_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about rain, snow and thunderstorms.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class WeatherGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "weather-game",
        ("effects/weather-and-sky/thunderstorm.json", "effects/thunderstorm.json"),
        ("effects/sounds/thunder-over-the-hills.json", "effects/sounds/thunder-over-the-hills.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheYardGetsWetAndThunderFollowsTheLightning()
    {
        using HeadlessGame<WeatherGame> game = HeadlessGame.Start(start => new WeatherGame(start), data: folder.Data);
        Assert.Equal(0f, game.Game.World.Wetness);

        game.Play("wait 900 steps");
        float wet = game.Game.World.Wetness;
        Assert.InRange(wet, 0.4f, 1f);
        Assert.InRange(game.PlayedSounds.Count(sound => sound.File == "effects/sounds/thunder-over-the-hills.json"), 1, 4);
        PlayedSound rain = Assert.Single(game.PlayedSounds, sound => sound.File == "effects/thunderstorm.json");
        Assert.True(rain is { IsLoop: true, StoppedStep: null });

        // Without rain, everything slowly dries.
        game.Play("hold fair for 600 steps");
        Assert.True(game.Game.World.Wetness < wet);
    }

    [Fact]
    public void ALoadedYardIsAsWetAsTheSavedOne()
    {
        using HeadlessGame<WeatherGame> played = HeadlessGame.Start(start => new WeatherGame(start), data: folder.Data);
        played.Play("wait 400 steps");
        using HeadlessGame<WeatherGame> loaded = HeadlessGame.Start(start => new WeatherGame(start), data: folder.Data);
        loaded.Game.LoadWorld(played.Game.World);

        Assert.Equal(played.Game.World, loaded.Game.World);
    }

    [Fact]
    public void ItRains()
    {
        using HeadlessGame<WeatherGame> game = HeadlessGame.Start(start => new WeatherGame(start), canTakeScreenshots: true, data: folder.Data);
        game.Play("wait 120 steps");
        Image before = game.TakeScreenshot();
        Assert.Equal(0, CountChanges(before, game.TakeScreenshot()));

        game.Play("wait 5 steps");
        Assert.True(CountChanges(before, game.TakeScreenshot()) > 1000);
    }

    private static int CountChanges(Image one, Image other)
    {
        return Enumerable.Range(0, one.Width * one.Height)
            .Count(place => one.GetPixel(place % one.Width, place / one.Width) != other.GetPixel(place % one.Width, place / one.Width));
    }
}
