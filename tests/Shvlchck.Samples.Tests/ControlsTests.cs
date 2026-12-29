// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Controls;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests;

/// <summary>The test program for gamepads that vibrate, and for choosing keys and buttons.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ControlsTests : IDisposable
{
    private readonly HeadlessGame<ControlsGame> game = HeadlessGame.Start(start => new ControlsGame(start));

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void EachLineAsksForItsVibration()
    {
        game.Play("press menu-select");
        Assert.Equal([new PlayedVibration(1, 0f, 0.35f, 0.08f)], game.PlayedVibrations);

        game.Play("press menu-down\npress menu-down\npress menu-select");

        // The heavy blow has two requests.
        Assert.Equal(3, game.PlayedVibrations.Count);
        Assert.Equal((1f, 0.6f), (game.PlayedVibrations[1].Slow, game.PlayedVibrations[1].Quick));
    }

    [Fact]
    public void PausingStopsWhatStillGoesOn()
    {
        for (int line = 0; line < 5; line++)
        {
            game.Play("press menu-down");
        }

        game.Play("press menu-select\nwait 30 steps\npress pause");

        PlayedVibration shudder = Assert.Single(game.PlayedVibrations);
        Assert.Equal(5f, shudder.Seconds);
        Assert.NotNull(shudder.StoppedStep);
        Assert.True(game.Game.IsPaused);

        game.Play("press pause");
        Assert.False(game.Game.IsPaused);
    }

    [Fact]
    public void ThePlayerCanChangeTheStrength()
    {
        for (int line = 0; line < 7; line++)
        {
            game.Play("press menu-down");
        }

        game.Play("press menu-left\npress menu-left");

        Assert.Contains("\"vibrationStrength\": 80", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void AChosenKeyIsStillThereAfterARestart()
    {
        PlayerFiles player = PlayerFiles.InMemory();

        using (HeadlessGame<ControlsGame> first = HeadlessGame.Start(start => new ControlsGame(start), playerFiles: player))
        {
            OpenLine(first, "Keys and buttons");
            first.Play("press menu-down\npress menu-down\npress menu-select\npress control keyJ\nwait 1 step");
            AssertReports(first, "\"jump\": \"keyJ, gamepadSouth\"");

            first.Play("press menu-back");
            AssertReports(first, "\"selectedMenuItem\": \"chooseKeys\"");
        }

        using HeadlessGame<ControlsGame> second = HeadlessGame.Start(start => new ControlsGame(start), playerFiles: player);
        OpenLine(second, "Keys and buttons");
        AssertReports(second, "\"jump\": \"keyJ, gamepadSouth\"");
    }

    [Fact]
    public void TheKeysCanBeTriedAndLeft()
    {
        OpenLine(game, "Try the keys");
        game.Play("hold jump for 1 step");
        Assert.True(game.Game.IsTrying);
        AssertReports(game, "\"jump\": true");

        game.Play("press pause\npress menu-down\npress menu-select");

        Assert.False(game.Game.IsTrying);
        Assert.False(game.Game.IsPaused);
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        using HeadlessGame<ControlsGame> drawn = HeadlessGame.Start(start => new ControlsGame(start), canTakeScreenshots: true);
        drawn.TakeScreenshot();
        OpenLine(drawn, "Keys and buttons");
        drawn.Play("press menu-down\npress menu-down\npress menu-select\npress control keyF\nwait 1 step");
        SavePicture(drawn, "keys-used-twice");
        drawn.Play("press menu-select");
        SavePicture(drawn, "keys-waiting");
        drawn.Play("press control keyEscape\npress menu-back\npress menu-down\npress menu-select\nhold jump for 1 step");
        SavePicture(drawn, "keys-tried");
    }

    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (VibrationsFile.Format.CreateSchema(), "games/prototypes/Controls/src/schemas/vibrations.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/prototypes/Controls/src/schemas/menus.schema.json"));
    }

    private static void OpenLine(HeadlessGame<ControlsGame> target, string text)
    {
        int line = text == "Keys and buttons" ? 8 : 9;

        for (int press = 0; press < line; press++)
        {
            target.Play("press menu-down");
        }

        target.Play("press menu-select");
    }

    private static void AssertReports(HeadlessGame<ControlsGame> target, string expected)
    {
        Assert.Contains(expected, target.GetState().ToJson(), StringComparison.Ordinal);
    }

    /// <summary>A picture to look at. The test only makes sure that drawing works.</summary>
    private static void SavePicture(HeadlessGame<ControlsGame> target, string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "pictures", name + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        target.TakeScreenshot().SavePng(path);
    }
}
