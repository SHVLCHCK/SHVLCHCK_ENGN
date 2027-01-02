// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Moving.RunAndJump;

namespace Shvlchck.Spaces.Tests.Moving;

/// <summary>Runs and jumps with the real data.</summary>
public sealed class RunAndJumpTests
{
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
