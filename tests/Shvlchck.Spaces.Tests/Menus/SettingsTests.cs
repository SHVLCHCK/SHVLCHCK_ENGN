// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Menus.SettingsAndKeys;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;

namespace Shvlchck.Spaces.Tests.Menus;

/// <summary>The room that shows what each setting does.</summary>
public sealed class SettingsTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("menus/settings-and-keys");

    private SettingsSpace Space => game.Get<SettingsSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void CalmEffectsStopTheShaking()
    {
        game.Play("press change\nwait 2 steps");
        Assert.True(Space.IsShaking);
        game.AssertPlayed("explosion");
        game.PlayUntil("wait 1 step", () => !Space.IsShaking);

        Choose("calm", "press menu-select");
        game.Play("press change\nwait 2 steps");
        Assert.False(Space.IsShaking);
    }

    [Fact]
    public void ItsOwnLineChangesTheColor()
    {
        Assert.Equal("blue", Space.Settings.GetChoice("color"));
        Choose("color", "press menu-right");
        Assert.Equal("green", Space.Settings.GetChoice("color"));
    }

    /// <summary>Only the keys of this room are the real ones.</summary>
    [Fact]
    public void TheSettingsOfTheGameStay()
    {
        PlayerSettings before = game.Game.Flow.Settings.Current;
        Choose("textSize", "press menu-right");
        Assert.True(Space.Settings.Current.TextScale > 1f);
        Assert.Equal(before, game.Game.Flow.Settings.Current);
    }

    [Fact]
    public void EscapeClosesThePageAndOnlyThenLeadsToTheMap()
    {
        game.Play("press use\nwait 2 steps\nhold menu-back and back-to-map and pause for 1 step\nwait 2 steps");
        Assert.False(Space.IsPageOpen);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);

        game.Play("press back-to-map\nwait 1 step");
        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);
    }

    private void Choose(string line, string script)
    {
        game.Play("press use\nwait 1 step");
        Assert.True(Space.IsPageOpen);
        string selected = $"\"selectedMenuItem\": \"{line}\"";

        for (int press = 0; press < 12 && !game.GetState().ToJson().Contains(selected, StringComparison.Ordinal); press++)
        {
            game.Play("press menu-down");
        }

        Assert.Contains(selected, game.GetState().ToJson());
        game.Play($"{script}\npress menu-back\nwait 2 steps");
        Assert.False(Space.IsPageOpen);
    }
}
