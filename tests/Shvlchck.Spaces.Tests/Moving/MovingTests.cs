// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Moving.BetweenAreas;
using Shvlchck.Games.Spaces.Moving.FromAbove;
using Shvlchck.Games.Spaces.Moving.RunAndJump;

namespace Shvlchck.Spaces.Tests.Moving;

/// <summary>Plays the space Moving with its real data.</summary>
public sealed class MovingTests
{
    [Fact]
    public void ThePlayerWalksAndIsSlowerWithTheKeyForIt()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();
        float start = space.Player.Feet.X;
        game.Play("hold move-right for 30 steps");
        float fast = space.Player.Feet.X - start;
        game.Play("wait 30 steps");
        start = space.Player.Feet.X;
        game.Play("hold move-right and walk-slowly for 30 steps");

        Assert.True(fast > 1f);
        Assert.InRange(space.Player.Feet.X - start, 0.1f, fast * 0.7f);
    }

    [Fact]
    public void WallsStopThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();
        game.Play("hold move-down for 300 steps");

        Assert.Equal(1f, space.Player.Feet.Y);
        Assert.True(space.Player.IsFree);
    }

    [Fact]
    public void TheFollowerFindsItsWayAroundTheWalls()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();

        // To the left and through the gap into the upper rooms.
        game.PlayUntil("hold move-left for 1 step", () => space.Player.Feet.X <= 7.6f);
        game.Play("hold move-up for 120 steps");
        Assert.True(space.Player.Feet.Y > 8f, $"{space.Player.Feet}");
        game.Play("wait 300 steps");

        Assert.InRange(Vector2.Distance(space.Player.Feet, space.Follower.Feet), 0f, 2f);
    }

    [Fact]
    public void ALongPressJumpsHigherThanAShortOne()
    {
        float high = MeasureJump("hold jump for 40 steps");
        float low = MeasureJump("hold jump for 2 steps\nwait 38 steps");
        Assert.True(high > low + 1f, $"A long press jumps {high} tiles high, and a short one {low}.");
    }

    [Fact]
    public void ThePlayerLandsOnALedgeFromBelow()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/run-and-jump");
        RunAndJumpSpace space = game.Get<RunAndJumpSpace>();
        game.PlayUntil("hold move-right for 1 step", () => space.Player.Feet.X >= 13f);
        float ground = space.Player.Feet.Y;
        game.Play("wait 20 steps\nhold jump for 30 steps\nwait 30 steps");

        Assert.True(space.Player.IsOnGround);
        Assert.True(space.Player.Feet.Y > ground + 1f, $"{space.Player.Feet}");
        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/placeholder_jump.wav");
    }

    [Fact]
    public void NobodyFallsOutOfTheMap()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/run-and-jump");
        RunAndJumpSpace space = game.Get<RunAndJumpSpace>();

        for (int jump = 0; jump < 20; jump++)
        {
            game.Play("hold move-right and jump for 25 steps\nhold move-right for 15 steps");
            Assert.True(space.Player.Feet.Y >= 2f, $"{space.Player.Feet}");
        }

        Assert.True(space.Player.Feet.X > 40f, $"{space.Player.Feet}");
    }

    [Fact]
    public void AColoredTileLeadsToAnotherAreaAndBack()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/between-areas");
        BetweenAreasSpace space = game.Get<BetweenAreasSpace>();
        string first = space.Area.FileName;
        game.PlayUntil("hold move-right for 1 step", () => space.IsOnTheWay);
        Assert.Equal(first, space.Area.FileName);
        game.PlayUntil("wait 1 step", () => !space.IsOnTheWay);

        Assert.NotEqual(first, space.Area.FileName);
        Assert.Contains("second area", space.TopText);

        // The player stands on the tile that leads back, and stays until they leave it and come again.
        game.Play("wait 60 steps");
        Assert.False(space.IsOnTheWay);
        game.Play("hold move-right for 40 steps");
        game.PlayUntil("hold move-left for 1 step", () => space.IsOnTheWay);
        game.PlayUntil("wait 1 step", () => !space.IsOnTheWay);
        Assert.Equal(first, space.Area.FileName);
    }

    [Fact]
    public void ThePlayerStandsStillOnTheWay()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/between-areas");
        BetweenAreasSpace space = game.Get<BetweenAreasSpace>();
        game.PlayUntil("hold move-right for 1 step", () => space.IsOnTheWay);
        game.Play("hold move-right for 6 steps");
        Vector2 feet = space.Player.Feet;
        game.Play("hold move-left for 5 steps");

        Assert.Equal(feet, space.Player.Feet);
        Assert.Equal(space.Player.PreviousFeet, space.Player.Feet);
    }

    private static float MeasureJump(string script)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/run-and-jump");
        RunAndJumpSpace space = game.Get<RunAndJumpSpace>();
        float ground = space.Player.Feet.Y;
        float highest = ground;

        game.Play(script, () => highest = MathF.Max(highest, space.Player.Feet.Y));
        return highest - ground;
    }
}
