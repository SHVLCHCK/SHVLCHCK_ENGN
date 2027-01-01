// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Walks through the street at night with its real data.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class LampsTests
{
    [Fact]
    public void AKeyTurnsTheLampsOffAndOn()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/lamps-and-night");
        LampsSpace space = game.Get<LampsSpace>();
        game.Play("press use\nwait 1 step");
        Assert.False(space.AreLampsOn);
        game.AssertPlayed("sounds/placeholder_menu-select.wav");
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

    /// <summary>The same lamps light the street in 3D and the flat map, so both get darker without them.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutLampsThePictureIsDarker(bool isFlat)
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/lamps-and-night", canTakeScreenshots: true);
            LampsSpace space = game.Get<LampsSpace>();
            game.Play(isFlat ? "press change\nwait 5 steps" : "wait 5 steps");
            Assert.Equal(isFlat, space.IsFlat);
            float bright = PictureComparison.MeasureBrightness(game.TakeScreenshot());

            game.Play("press use\nwait 5 steps");
            Image night = game.TakeScreenshot();
            float dark = PictureComparison.MeasureBrightness(night);

            Assert.True(dark < bright * 0.8f, $"With lamps, the picture is {bright} bright, and without them {dark}.");
            return night;
        });
    }
}
