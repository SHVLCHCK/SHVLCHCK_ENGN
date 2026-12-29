// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about water, weather, slime and jelly in a flat level.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SplashGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "splash-game",
        ("effects/water/calm-pond-2d.json", "effects/calm-pond-2d.json"),
        ("effects/weather-and-sky/downpour-2d.json", "effects/downpour-2d.json"),
        ("effects/sounds/near-thunder.json", "effects/sounds/near-thunder.json"),
        ("effects/nature-and-ground/green-slime-2d.json", "effects/green-slime-2d.json"),
        ("effects/nature-and-ground/wobbling-jelly-2d.json", "effects/wobbling-jelly-2d.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AJumpMakesASplashAndLetsTheHeroWobble()
    {
        using HeadlessGame<SplashGame> game = HeadlessGame.Start(start => new SplashGame(start), data: folder.Data);
        game.Play("wait 10 steps\nhold jump for 1 step\nwait 55 steps");

        Assert.True(game.Game.Hero.X > -4f);
        Assert.True(game.Game.Pond.DropCount > 0);
        Assert.False(game.Game.Wobble.IsAtRest);
    }

    [Fact]
    public void ThePictureShowsThePondTheRainAndTheSlime()
    {
        using HeadlessGame<SplashGame> game = HeadlessGame.Start(start => new SplashGame(start), canTakeScreenshots: true, data: folder.Data);
        game.Play("wait 60 steps");
        Image picture = game.TakeScreenshot();
        Color pond = picture.GetPixel(picture.Width * 3 / 5, picture.Height * 4 / 5);
        int green = Enumerable.Range(0, picture.Width * picture.Height)
            .Select(place => picture.GetPixel(place % picture.Width, place / picture.Width))
            .Count(color => color.Green > color.Red * 1.3f && color.Green > color.Blue * 1.3f);

        Assert.True(pond.Blue > pond.Red);
        Assert.True(green > 500);
    }
}
