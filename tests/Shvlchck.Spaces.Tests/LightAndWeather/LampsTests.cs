// 261231_code
// 261231_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Walks through the street at night with its real data.</summary>
public sealed class LampsTests
{
    [Fact]
    public void AKeyTurnsTheLampsOffAndOn()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/lamps-and-night");
        LampsSpace space = game.Get<LampsSpace>();
        game.Play("press use\nwait 1 step");
        Assert.False(space.AreLampsOn);
        game.AssertPlayed("menu-select");
        game.Play("press use\nwait 1 step");
        Assert.True(space.AreLampsOn);
    }

    [Fact]
    public void ThePlayerWalksInBothViews()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/lamps-and-night");
        LampsSpace space = game.Get<LampsSpace>();
        float start = space.Player.Feet.X;
        game.Play("hold move-right for 20 steps\npress change");
        float middle = space.Player.Feet.X;
        game.Play("hold move-right for 20 steps");

        Assert.True(middle > start + 0.5f);
        Assert.True(space.Player.Feet.X > middle + 0.5f);
    }
}
