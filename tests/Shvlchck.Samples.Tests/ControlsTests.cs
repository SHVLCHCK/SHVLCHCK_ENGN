// 261228_code
// 261228_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Controls;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests;

/// <summary>The test program for gamepads that vibrate.</summary>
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
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (VibrationsFile.Format.CreateSchema(), "games/prototypes/Controls/src/schemas/vibrations.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/prototypes/Controls/src/schemas/menus.schema.json"));
    }
}
