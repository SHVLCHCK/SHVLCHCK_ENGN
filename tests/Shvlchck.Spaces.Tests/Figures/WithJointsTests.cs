// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Figures.WithJoints;

namespace Shvlchck.Spaces.Tests.Figures;

/// <summary>Moves the figure with joints, with the real data.</summary>
public sealed class WithJointsTests
{
    private const string Name = "figures/with-joints";

    [Fact]
    public void TheFigureWavesWhileItWalks()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        JointsSpace space = game.Get<JointsSpace>();
        Assert.Equal("stand", space.Figure.Player.Playing);
        game.Play("hold move-right for 20 steps\nhold move-right and use for 5 steps");

        Assert.Equal("walk", space.Figure.Player.Playing);
        Assert.Equal("wave", space.Figure.Player.PlayingOver);
        game.Play("wait 120 steps");
        Assert.Equal("stand", space.Figure.Player.Playing);
        Assert.Null(space.Figure.Player.PlayingOver);
    }

    /// <summary>The feet come down by the way that the figure goes and not by the time, so they never slide.</summary>
    [Fact]
    public void TheFeetFollowTheWay()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        JointsSpace space = game.Get<JointsSpace>();
        game.Play("wait 120 steps");
        Assert.Equal(0, space.Footsteps);
        float start = space.Player.Feet.X;
        game.PlayUntil("hold move-right for 1 step", () => space.Footsteps == 4);

        // One round with two footsteps is 36 of the 40 parts of its height.
        float round = 1.6f * 36f / 40f;
        Assert.InRange(space.Player.Feet.X - start, round, round * 2.5f);
    }

    [Fact]
    public void TheHatGoesOnAndOff()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        JointsSpace space = game.Get<JointsSpace>();
        game.Play("press next-attack");
        Assert.Contains("hat", space.Figure.Chosen);
        game.Play("press next-attack");
        Assert.DoesNotContain("hat", space.Figure.Chosen);
    }
}
