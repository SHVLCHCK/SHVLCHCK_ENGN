// 261231_code
// 261231_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.LightAndWeather.Materials;

namespace Shvlchck.Spaces.Tests.LightAndWeather;

/// <summary>Goes along the row of materials with its real data.</summary>
public sealed class MaterialsTests
{
    [Fact]
    public void TheKeysGoAlongTheRowAndStopAtItsEnds()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/materials");
        MaterialsSpace space = game.Get<MaterialsSpace>();
        game.Play("press move-left\nwait 1 step");
        Assert.Equal(0, space.Chosen);
        Assert.StartsWith("Gold", space.TopText, StringComparison.Ordinal);

        for (int press = 0; press < 10; press++)
        {
            game.Play("press move-right\nwait 1 step");
        }

        Assert.Equal(6, space.Chosen);
        Assert.StartsWith("Lava", space.TopText, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheChosenThingGetsWet()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/materials");
        MaterialsSpace space = game.Get<MaterialsSpace>();
        game.Play("press change\nwait 1 step");
        Assert.Equal(1f, space.ChosenMaterial.Wetness);
        Assert.EndsWith("wet", space.TopText, StringComparison.Ordinal);

        game.Play("press move-right\nwait 1 step");
        Assert.Equal(0f, space.ChosenMaterial.Wetness);
        game.Play("press move-left\nwait 1 step\npress change\nwait 1 step");
        Assert.Equal(0f, space.ChosenMaterial.Wetness);
    }

    [Fact]
    public void BoxesBecomeBalls()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("light-and-weather/materials");
        MaterialsSpace space = game.Get<MaterialsSpace>();
        game.Play("press use\nwait 1 step");
        Assert.True(space.AreBalls);
        game.Play("press use\nwait 1 step");
        Assert.False(space.AreBalls);
    }
}
