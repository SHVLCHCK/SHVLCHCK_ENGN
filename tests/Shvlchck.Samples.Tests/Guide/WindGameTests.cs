// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about the wind and what moves in it.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class WindGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "wind-game",
        ("effects/weather-and-sky/gusts.json", "effects/gusts.json"),
        ("effects/nature-and-ground/meadow.json", "effects/meadow.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheWindCarriesTheBallUntilItRests()
    {
        using HeadlessGame<WindGame> game = HeadlessGame.Start(start => new WindGame(start), data: folder.Data);
        game.Play("wait 180 steps");
        Assert.True(game.Game.BallPosition.X < -1f, "The gusts of the library blow to the left.");
        Assert.True(game.Game.WindSpeed > 0f);

        game.Play("hold calm for 130 steps");
        Vector3 resting = game.Game.BallPosition;
        Assert.Equal(0f, game.Game.WindSpeed);

        game.Play("hold calm for 30 steps");
        Assert.Equal(resting, game.Game.BallPosition);
    }

    [Fact]
    public void TheLawnMoves()
    {
        using HeadlessGame<WindGame> game = HeadlessGame.Start(start => new WindGame(start), canTakeScreenshots: true, data: folder.Data);
        game.Play("wait 60 steps");
        Image before = game.TakeScreenshot();
        Assert.Empty(FindChanges(before, game.TakeScreenshot()));

        game.Play("wait 20 steps");
        Assert.True(FindChanges(before, game.TakeScreenshot()).Count() > 1000);
    }

    /// <summary>Lists the places in the lower half of the picture that have another color.</summary>
    private static IEnumerable<int> FindChanges(Image one, Image other)
    {
        return Enumerable.Range(one.Width * one.Height / 2, one.Width * one.Height / 2)
            .Where(place => one.GetPixel(place % one.Width, place / one.Width) != other.GetPixel(place % one.Width, place / one.Width));
    }
}
