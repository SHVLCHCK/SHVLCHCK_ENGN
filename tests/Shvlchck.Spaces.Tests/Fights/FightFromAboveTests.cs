// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Fights.FromAbove;

namespace Shvlchck.Spaces.Tests.Fights;

/// <summary>Plays the fight from above with its real data. At the start, a red block is six tiles below the player, who faces it.</summary>
public sealed class FightFromAboveTests
{
    [Fact]
    public void AnArrowFliesUntilItHits()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        game.PlayUntil("hold arrow for 1 step", () => space.Fight.Shots.Length > 0);
        Vector2 start = space.Fight.Shots[0].Place;
        game.Play("wait 5 steps");

        // It is on its way, so the red block has not been hit yet.
        Assert.True(space.Fight.Shots[0].Place.Y < start.Y - 1f);
        Assert.Equal(0, CountLostHealth(space));

        game.PlayUntil("wait 1 step", () => space.Fight.Shots.Length == 0);
        Assert.Equal(1, CountLostHealth(space));
        AssertPlayed(game, "sounds/placeholder_shot.wav");
        AssertPlayed(game, "sounds/placeholder_hit.wav");
    }

    [Fact]
    public void AFireballExplodesWhereItEnds()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        game.PlayUntil("hold fireball for 1 step", () => space.Fight.Shots.Length > 0);
        Assert.Equal(0, space.Fight.Clouds.Length);
        game.PlayUntil("wait 1 step", () => space.Fight.Clouds.Length > 0);
        game.PlayUntil("wait 1 step", () => space.Fight.Clouds.Length == 0);

        // The fireball takes one health and its explosion two, which is all that a red block has.
        Assert.Equal(1, space.BeatenCount);
        AssertPlayed(game, "sounds/placeholder_explosion.wav");
    }

    [Fact]
    public void LightningHitsAtOnceAndNothingFlies()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        game.PlayUntil("hold lightning for 1 step", () => space.Player.Part is StrikePart);
        game.Play("wait 1 step");

        Assert.Equal(0, space.Fight.Shots.Length);
        Assert.Equal(2, CountLostHealth(space));
        AssertPlayed(game, "sounds/placeholder_lightning.wav");
    }

    [Fact]
    public void ARedBlockNoticesWarnsAndThenStrikes()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        int health = space.Player.Health;

        // The red block is just too far away to notice a player who stands still, so go a little closer.
        game.Play("hold move-down for 20 steps");
        game.PlayUntil("wait 1 step", () => FindEnemies(space).Any(enemy => enemy.Part is WarnPart), mostTimes: 1200);
        Assert.Equal(health, space.Player.Health);
        game.PlayUntil("wait 1 step", () => space.Player.Health < health);

        AssertPlayed(game, "sounds/placeholder_warning.wav");
        AssertPlayed(game, "sounds/placeholder_hurt.wav");
    }

    [Fact]
    public void TheSwordBeatsARedBlockAndANewOneComesLater()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        int all = FindEnemies(space).Length;
        PlayWithSword(game, space);

        Assert.Equal(1, space.BeatenCount);
        Assert.Contains("Beaten: 1", space.TopText);
        AssertPlayed(game, "sounds/placeholder_sword.wav");
        AssertPlayed(game, "sounds/placeholder_beaten.wav");

        game.PlayUntil("wait 1 step", () => FindEnemies(space).Length < all);

        // It comes only when the player is far enough away from its home.
        game.Play("hold move-up for 120 steps");
        game.PlayUntil("wait 1 step", () => FindEnemies(space).Length == all, mostTimes: 900);
    }

    [Fact]
    public void ABeatenPlayerBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");
        FightFromAboveSpace space = game.Get<FightFromAboveSpace>();
        Fight before = space.Fight;
        game.Play("hold move-down for 20 steps");
        game.PlayUntil("wait 10 steps", () => space.Player.IsBeaten, mostTimes: 1000);
        game.PlayUntil("wait 1 step", () => space.Fight != before);

        Assert.Equal(space.Player.MostHealth, space.Player.Health);
        Assert.Equal(0, space.BeatenCount);
    }

    /// <summary>Goes to the closest red block and strikes, until one is beaten.</summary>
    private static void PlayWithSword(HeadlessGame<SpacesGame> game, FightFromAboveSpace space)
    {
        for (int step = 0; step < 3000 && space.BeatenCount == 0; step++)
        {
            Fighter closest = FindEnemies(space).MinBy(enemy => Vector2.Distance(enemy.Feet, space.Player.Feet))!;
            Vector2 way = closest.Feet - space.Player.Feet;
            string direction = MathF.Abs(way.X) > MathF.Abs(way.Y)
                ? way.X > 0f ? "move-right" : "move-left"
                : way.Y > 0f ? "move-up" : "move-down";
            game.Play(way.Length() < 1.6f && step % 2 == 0 ? $"hold {direction} and sword for 1 step" : $"hold {direction} for 1 step");
        }
    }

    private static Fighter[] FindEnemies(FightFromAboveSpace space)
    {
        return [.. space.Fight.Fighters.ToArray().Where(fighter => fighter.Side == FightSide.Enemies)];
    }

    private static int CountLostHealth(FightFromAboveSpace space)
    {
        return FindEnemies(space).Sum(enemy => enemy.MostHealth - enemy.Health);
    }

    private static void AssertPlayed(HeadlessGame<SpacesGame> game, string sound)
    {
        Assert.Contains(game.PlayedSounds, played => played.File == sound);
    }
}
