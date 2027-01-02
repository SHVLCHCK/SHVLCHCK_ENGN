// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Physics.BallsAndPlatforms;
using Shvlchck.Physics;

namespace Shvlchck.Spaces.Tests.Physics;

/// <summary>Rolls the balls of the space Physics with its real data.</summary>
public sealed class BallsAndPlatformsTests
{
    [Fact]
    public void BallsRollAndLieStillOnTheGround()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/balls-and-platforms");
        BallsSpace space = game.Get<BallsSpace>();
        Vector3 start = space.Player.Position;
        game.Play("wait 60 steps");
        Assert.InRange(Vector3.Distance(start, space.Player.Position), 0f, 0.05f);

        game.Play("hold move-down for 20 steps");
        Assert.True(space.Player.Position.Z > start.Z + 0.1f);
        Assert.NotEqual(Quaternion.Identity, space.Player.Rotation);
    }

    [Fact]
    public void ThePlatformCarriesABall()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/balls-and-platforms");
        BallsSpace space = game.Get<BallsSpace>();
        game.PlayUntil("wait 1 step", () => space.Platform.Position.X < -2.4f && space.Platform.Position.X > space.Platform.PreviousPosition.X);
        Ball ball = space.Balls[1];
        ball.PlaceAt(space.Platform.Position + new Vector3(0f, 0.25f + ball.Radius, 0f));
        game.PlayUntil("wait 1 step", () => space.Platform.Position.X > 2.4f);

        Assert.InRange(ball.Position.X, 1.2f, 3.8f);
        Assert.True(ball.Position.Y > 0f);
    }

    /// <summary>A player with patience comes across: wait for the platform, ride on it, and roll up the slope.</summary>
    [Fact]
    public void ThePlayerComesOverTheGapIntoTheField()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/balls-and-platforms");
        BallsSpace space = game.Get<BallsSpace>();

        // In front of the green ball, so that it does not roll ahead.
        game.PlayUntil("hold move-down for 1 step", () => space.Player.Position.Z > 1f);
        RollTo(game, space, () => -5.5f, () => space.Platform.Position.X > 2.4f);
        RollTo(game, space, () => -5.5f, () => space.Platform.Position.X < -2.4f);
        RollTo(game, space, () => space.Platform.Position.X, () => space.Platform.Position.X > 2.45f);
        Assert.InRange(space.Player.Position.X, 0.5f, 4.5f);
        game.PlayUntil("hold move-right for 1 step", () => space.BallsInGoal == 1);

        game.AssertPlayed("sounds/placeholder_open.wav");
    }

    [Fact]
    public void ABallThatFallsIntoTheGapComesBack()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/balls-and-platforms");
        BallsSpace space = game.Get<BallsSpace>();
        Vector3 start = space.Player.Position;
        space.Player.PlaceAt(new Vector3(0f, -3f, 0f));
        game.PlayUntil("wait 1 step", () => Vector3.Distance(space.Player.Position, start) < 0.2f);
        game.Play("wait 1 step");

        game.AssertPlayed("sounds/placeholder_leave.wav");
    }

    [Fact]
    public void TheFieldCountsTheBallsInIt()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("physics/balls-and-platforms");
        BallsSpace space = game.Get<BallsSpace>();
        game.Play("wait 5 steps");
        Assert.Equal(0, space.BallsInGoal);

        space.Player.PlaceAt(new Vector3(18f, 1.8f, 0f));
        game.Play("wait 5 steps");
        Assert.Equal(1, space.BallsInGoal);
        Assert.Contains("1 of 3", space.TopText, StringComparison.Ordinal);

        game.Play("press use\nwait 5 steps");
        Assert.Equal(0, space.BallsInGoal);
    }

    /// <summary>Holds the key that brings the ball to a place from left to right and lets it rest there, until something is true.</summary>
    private static void RollTo(HeadlessGame<SpacesGame> game, BallsSpace space, Func<float> findPlace, Func<bool> isTrue)
    {
        for (int step = 0; step < 1200 && !isTrue(); step++)
        {
            float way = findPlace() - space.Player.Position.X - (space.Player.Velocity.X * 0.5f);
            game.Play(MathF.Abs(way) < 0.1f ? "wait 1 step" : $"hold {(way > 0f ? "move-right" : "move-left")} for 1 step");
        }

        Assert.True(isTrue(), $"The ball is at {space.Player.Position}.");
    }
}
