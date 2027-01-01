// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Physics.Floating;

namespace Shvlchck.Spaces.Tests.Physics;

/// <summary>Drives the boat of the space Floating with its real data.</summary>
public sealed class FloatingTests
{
    [Fact]
    public void EverythingStaysOnTheWaves()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/floating");
        FloatingSpace space = game.Get<FloatingSpace>();

        for (int second = 0; second < 15; second++)
        {
            game.Play("wait 60 steps");
            Assert.All(space.Crates.Append(space.Boat.Body), body =>
                Assert.InRange(body.Position.Y - space.FindWaterHeight(body.Position), -1.5f, 1.5f));
            Assert.True(Vector3.Transform(Vector3.UnitY, space.Boat.Body.Rotation).Y > 0.7f, "The boat has turned over.");
        }
    }

    [Fact]
    public void TheBoatDrivesAndSteers()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/floating");
        FloatingSpace space = game.Get<FloatingSpace>();
        game.Play("hold move-up for 180 steps");
        Assert.True(space.Boat.ForwardSpeed > 2f, $"The boat is only {space.Boat.ForwardSpeed} fast.");
        Assert.True(space.Boat.Body.Position.Z < -3f);

        game.Play("hold move-up and move-right for 90 steps");
        Assert.True(space.Boat.Forward.X > 0.2f, $"The boat faces {space.Boat.Forward}.");
    }

    [Fact]
    public void ACrateFallsIntoTheWaterWithASplash()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/floating");
        FloatingSpace space = game.Get<FloatingSpace>();
        game.Play("wait 120 steps");
        int before = space.SplashCount;
        game.Play("press use\nwait 120 steps");

        Assert.True(space.SplashCount > before);
        Assert.NotEmpty(game.PlayedSounds);
    }
}
