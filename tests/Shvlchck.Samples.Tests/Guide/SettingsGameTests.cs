// 261229_code
// 261229_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about the page for settings.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SettingsGameTests : IDisposable
{
    private readonly GuideGameData folder = new(["keys-game", "settings-game"]);
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheLineOfTheGameCountsAtOnceAndAfterARestart()
    {
        using (HeadlessGame<SettingsGame> game = Start(canDraw: false))
        {
            Assert.Equal(2f, MeasureWallSpeed(game), 0.01f);

            game.Play("press pause");
            GoTo(game, "difficulty");
            game.Play("press menu-right\npress menu-back");
            Assert.Equal(4f, MeasureWallSpeed(game), 0.01f);
        }

        using HeadlessGame<SettingsGame> afterRestart = Start(canDraw: false);
        Assert.Equal(4f, MeasureWallSpeed(afterRestart), 0.01f);
        Assert.Contains("\"difficulty\": \"hard\"", afterRestart.GetState().ToJson());
    }

    /// <summary>Draws the page with each line selected at each text size.</summary>
    [Fact]
    public void EveryLineCanBeDrawnAtEveryTextSize()
    {
        SavedPicture.Draw(() =>
        {
            using HeadlessGame<SettingsGame> game = Start(canDraw: true);
            game.Play("press pause");
            Image last = game.TakeScreenshot();

            for (int size = 0; size < 3; size++)
            {
                GoTo(game, "textSize");
                game.Play("press menu-select");
                GoTo(game, "mainVolume");

                do
                {
                    Image next = game.TakeScreenshot();
                    Assert.NotNull(PictureComparison.DescribeDifference(last, next));
                    last = next;
                    game.Play("press menu-down");
                }
                while (ReadSelected(game) != "mainVolume");
            }

            GoTo(game, "originalSettings");
            game.Play("press menu-select");
            Assert.Equal("no", ReadSelected(game));
            return game.TakeScreenshot();
        });
    }

    private static float MeasureWallSpeed(HeadlessGame<SettingsGame> game)
    {
        float before = game.Game.WallHeight;
        game.Play("wait 60 steps");
        return before - game.Game.WallHeight;
    }

    private static void GoTo(HeadlessGame<SettingsGame> game, string line)
    {
        while (ReadSelected(game) != line)
        {
            game.Play("press menu-down");
        }
    }

    private static string? ReadSelected(HeadlessGame<SettingsGame> game)
    {
        return (string?)JsonNode.Parse(game.GetState().ToJson())!["selectedMenuItem"];
    }

    private HeadlessGame<SettingsGame> Start(bool canDraw)
    {
        return HeadlessGame.Start(
            start => new SettingsGame(start), canTakeScreenshots: canDraw, data: folder.Data, playerFiles: player);
    }
}
