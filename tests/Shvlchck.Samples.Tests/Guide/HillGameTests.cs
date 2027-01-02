// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about painted places and first-time tips.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class HillGameTests : IDisposable
{
    private readonly GuideGameData folder = new("hill-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheDoorMakesItNightAndDayAgain()
    {
        using HeadlessGame<HillGame> game = Start();
        game.Play("hold move-right for 50 steps\npress menu-select\nwait 60 steps");
        Assert.Equal("hill-at-night", (string)Read(game)["place"]!);
        Assert.Equal(["door", "moon", "window"], ((string)Read(game)["things"]!).Split(", ").Order());

        game.Play("press menu-select\nwait 60 steps");
        Assert.Equal("hill-by-day", (string)Read(game)["place"]!);
    }

    [Fact]
    public void TheMouseFindsTheDoorInThePicture()
    {
        using HeadlessGame<HillGame> game = Start();

        // The door is 112.5 pixels to the right and 45 above the lower edge, in a view of 480 x 270 in a window of 1280 x 720.
        game.Play("move mouse to 940 600\npress menu-click\nwait 1 step");

        Assert.Equal("hill-at-night", (string)Read(game)["place"]!);
    }

    [Fact]
    public void ATipThatWasReadDoesNotComeAgain()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<HillGame> game = Start(playerFiles))
        {
            game.Play("wait 1 step");
            Assert.Equal("walk", ReadTip(game));
            game.Play("wait 800 steps\nhold move-right for 50 steps");
            Assert.Equal("door", ReadTip(game));
            game.Play("press menu-select");
            Assert.Null(ReadTip(game));
        }

        using HeadlessGame<HillGame> restarted = Start(playerFiles);
        restarted.Play("hold move-right for 50 steps\nwait 100 steps");
        Assert.Null(ReadTip(restarted));
    }

    [Fact]
    public void TheHillAtNightLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<HillGame> game = Start(canTakeScreenshots: true);
            game.Play("hold move-right for 50 steps\npress menu-select\nwait 120 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("PaintedPlace.png", picture);
    }

    private HeadlessGame<HillGame> Start(PlayerFiles? playerFiles = null, bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(
            start => new HillGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data, playerFiles: playerFiles ?? PlayerFiles.InMemory());
    }

    private static JsonNode Read(HeadlessGame<HillGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }

    private static string? ReadTip(HeadlessGame<HillGame> game)
    {
        string? current = (string?)Read(game)["tips"]!["current"];
        return current == "none" ? null : current;
    }
}
