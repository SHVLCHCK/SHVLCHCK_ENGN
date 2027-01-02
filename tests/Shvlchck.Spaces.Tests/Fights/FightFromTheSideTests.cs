// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Fights.FromTheSide;

namespace Shvlchck.Spaces.Tests.Fights;

/// <summary>Plays the fight from the side with its real data. The closest red block walks to the right of the player.</summary>
public sealed class FightFromTheSideTests
{
    private const string Name = "fights/from-the-side";

    [Fact]
    public void ThePlayerRunsAndJumps()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        FightFromTheSideSpace space = game.Get<FightFromTheSideSpace>();
        game.PlayUntil("wait 1 step", () => space.Character.IsOnGround);
        float ground = space.Player.Feet.Y;
        game.Play("hold jump for 12 steps");

        Assert.True(space.Player.Feet.Y > ground + 1f);
        game.AssertPlayed("sounds/placeholder_jump.wav");
        game.PlayUntil("wait 1 step", () => space.Character.IsOnGround);
        Assert.Equal(ground, space.Player.Feet.Y, 0.01f);
    }

    [Fact]
    public void TheSwordBeatsARedBlock()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        FightFromTheSideSpace space = game.Get<FightFromTheSideSpace>();

        for (int step = 0; step < 3000 && space.BeatenCount == 0; step++)
        {
            Fighter closest = FindEnemies(space).MinBy(enemy => Vector2.Distance(enemy.Feet, space.Player.Feet))!;
            float way = closest.Feet.X - space.Player.Feet.X;
            string direction = way > 0f ? "move-right" : "move-left";
            game.Play(MathF.Abs(way) < 1.6f && step % 2 == 0 ? $"hold {direction} and sword for 1 step" : $"hold {direction} for 1 step");
        }

        Assert.Equal(1, space.BeatenCount);
        Assert.Contains("Beaten: 1", space.TopText);
        game.AssertPlayed("sounds/placeholder_sword.wav");
    }

    [Theory]
    [InlineData("arrow")]
    [InlineData("fireball")]
    public void AShotFliesAndHitsTheRedBlock(string attack)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        FightFromTheSideSpace space = game.Get<FightFromTheSideSpace>();
        game.PlayUntil("hold move-right for 1 step", () => FindEnemies(space).Any(enemy => enemy.Feet.X > space.Player.Feet.X && enemy.Feet.X - space.Player.Feet.X < 6f));
        game.PlayUntil($"hold {attack} for 1 step", () => space.Fight.Shots.Length > 0);
        game.PlayUntil("wait 1 step", () => space.BeatenCount > 0 || FindEnemies(space).Any(enemy => enemy.Health < enemy.MostHealth));
    }

    private static Fighter[] FindEnemies(FightFromTheSideSpace space)
    {
        return [.. space.Fight.Fighters.ToArray().Where(fighter => fighter.Side == FightSide.Enemies && !fighter.IsBeaten)];
    }
}
