// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Hearing.SoundsFromAPlace;

namespace Shvlchck.Spaces.Tests.Hearing;

/// <summary>The yard, the hall and everything that is heard there.</summary>
public sealed class SoundsFromAPlaceTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("sound/sounds-from-a-place");

    private PlacesSpace Space => game.Get<PlacesSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void TheRainStopsAndBeginsAgain()
    {
        game.Play("wait 1 step");
        Assert.Equal(1f, Space.Sounds.Rain.Share);
        game.Play("press change");
        Assert.Equal(0f, Space.Sounds.Rain.Share);
        Assert.Contains("It does not rain.", Space.TopText);
        game.Play("press change");
        Assert.Equal(1f, Space.Sounds.Rain.Share);
    }

    [Fact]
    public void TheDoorLeadsIntoTheHallAndCanBeClosed()
    {
        game.PlayUntil("hold move-up for 1 step", () => Space.Player.Feet.Y >= 8.1f);
        game.Play("press use\nhold move-left for 120 steps");
        Assert.False(Space.Sounds.IsDoorOpen);
        Assert.False(Space.IsInHall);

        game.Play("hold move-right for 20 steps\npress use\nhold move-left for 120 steps");
        Assert.True(Space.Sounds.IsDoorOpen);
        Assert.True(Space.IsInHall);
        Assert.Contains("echoes", Space.TopText);
        game.AssertPlayed("sounds/placeholder_open.wav");
    }

    [Fact]
    public void BehindAMenuNothingIsHeard()
    {
        game.Play("wait 1 step\npress pause\nwait 2 steps");
        PlaceSounds sounds = Space.Sounds;
        Assert.Equal((0f, 0f, 0f, 0f), (sounds.Fire.Share, sounds.River.Share, sounds.Bee.Share, sounds.Rain.Share));

        game.Play("press pause\nwait 2 steps");
        Assert.Equal((1f, 1f, 1f, 1f), (sounds.Fire.Share, sounds.River.Share, sounds.Bee.Share, sounds.Rain.Share));
    }

    [Fact]
    public void TheBeeFlies()
    {
        System.Numerics.Vector2 before = Space.Bee;
        game.Play("wait 20 steps");
        Assert.NotEqual(before, Space.Bee);
    }
}
