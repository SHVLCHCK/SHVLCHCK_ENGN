// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Figures.FinishedPictures;

namespace Shvlchck.Spaces.Tests.Figures;

/// <summary>Plays the animations of the figure, with the real data.</summary>
public sealed class FinishedPicturesTests
{
    private const string Name = "figures/finished-pictures";

    [Fact]
    public void TheFigureWalksOnlyWhileItMoves()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PicturesSpace space = game.Get<PicturesSpace>();
        Assert.Equal("stand", space.Figure.Animation.Name);
        HashSet<int> cells = [];

        for (int step = 0; step < 90; step++)
        {
            game.Play("hold move-right for 1 step");
            _ = cells.Add(space.Figure.Cell);
        }

        Assert.Equal("walk", space.Figure.Animation.Name);
        Assert.Equal([0, 1, 2], cells.Order());
        game.Play("wait 30 steps");
        Assert.Equal("stand", space.Figure.Animation.Name);
    }

    [Fact]
    public void WavingPlaysASoundAndEndsByItself()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PicturesSpace space = game.Get<PicturesSpace>();
        game.Play("press use");
        Assert.Equal("wave", space.Figure.Animation.Name);
        game.PlayUntil("wait 1 step", () => space.Figure.Animation.Name == "stand");
        _ = Assert.Single(game.PlayedSounds, sound => sound.File == "sounds/placeholder_menu-move.wav");
    }
}
