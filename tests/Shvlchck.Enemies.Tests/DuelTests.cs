// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>
/// The rat, the boar and the toad of Deep Sett, each alone against the heroine. What helped against them in that game still has to help.
/// </summary>
/// <remarks>
/// As long as the game was here, the same duels were played with its own enemies too. The number of blows and the seconds are those of the game.
/// </remarks>
public sealed class DuelTests
{
    private const int StepsPerSecond = TrialArena.StepsPerSecond;

    private static readonly Vector2 Hero = new(2.5f, 2f);
    private static readonly Vector2 Opponent = new(5.5f, 2f);

    public static TheoryData<string> Kinds => ["rat", "boar", "toad"];

    [Theory]
    [InlineData("rat", 0.93f)]
    [InlineData("boar", 1.67f)]
    [InlineData("toad", 2.13f)]
    public void WhoeverDoesNothingIsHurtAfterAboutTheSameTimeAsInTheGame(string kind, float secondsInTheGame)
    {
        // How long an enemy waits is chosen by chance, so many duels are counted.
        float seconds = Enumerable.Range(1, 40).Average(seed =>
        {
            (TrialArena arena, _) = Start(kind, seed: seed);
            return arena.StepUntil(() => arena.Hero.Health < 5);
        });

        Assert.InRange(seconds / secondsInTheGame, 0.8f, 1.25f);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AStepAsideHelpsWhenTheWarningNoLongerAims(string kind)
    {
        for (int seed = 1; seed <= 5; seed++)
        {
            (TrialArena arena, Enemy enemy) = Start(kind, seed: seed);
            arena.StepUntil(() => enemy.Fighter.Part is WarnPart);
            Vector2 aim = enemy.Fighter.Aim;
            arena.StepUntil(() => CountStepsOfWarningLeft(enemy) <= 9);

            // Until this attack is over.
            arena.StepSeconds(1f, new HeroWish(new Vector2(-aim.Y, aim.X)));
            Assert.Equal(5, arena.Hero.Health);
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ARollGetsHerThroughAnAttack(string kind)
    {
        (TrialArena arena, Enemy enemy) = Start(kind);
        arena.StepUntil(() => FindAttack(arena, enemy) is Vector2 attack && Vector2.Distance(attack, arena.Hero.Feet) < 1.4f);
        Vector2 toAttack = Vector2.Normalize(enemy.Fighter.Feet - arena.Hero.Feet);
        arena.Step(new HeroWish(toAttack, "roll"));
        arena.StepSeconds(20f / StepsPerSecond, new HeroWish(toAttack));

        Assert.Equal(5, arena.Hero.Health);
    }

    [Theory]
    [InlineData("rat", 2)]
    [InlineData("boar", 4)]
    [InlineData("toad", 2)]
    public void ItTakesAsManyBlowsAsInTheGame(string kind, int blows)
    {
        (TrialArena arena, Enemy enemy) = Start(kind, columns: 4, rows: 3, hero: new Vector2(1.5f, 1f), opponent: new Vector2(2.5f, 1f));
        int hits = 0;
        int health = enemy.Fighter.Health;

        for (int step = 0; step < 20 * StepsPerSecond && health > 0; step++)
        {
            Vector2 way = enemy.Fighter.Feet - arena.Hero.Feet;
            bool isNear = way.Length() < 1.4f;
            arena.Step(new HeroWish(Vector2.Normalize(way) * (isNear ? 0.01f : 1f), isNear && step % 24 == 0 ? "swing" : null));
            hits += enemy.Fighter.Health < health ? 1 : 0;
            health = enemy.Fighter.Health;
        }

        Assert.Equal((0, blows), (health, hits));
    }

    [Fact]
    public void ABoarThatRunsIntoAWallCanBeHitForAWhile()
    {
        (TrialArena arena, Enemy boar) = Start("boar", columns: 9, rows: 3, hero: new Vector2(1.5f, 1f), opponent: new Vector2(4.5f, 1f));
        arena.StepUntil(() => CountStepsOfWarningLeft(boar) <= 12);
        arena.StepSeconds(40f / StepsPerSecond, new HeroWish(Vector2.UnitY));
        Vector2 atWall = boar.Fighter.Feet;
        Assert.InRange(atWall.X, 0.4f, 1f);

        arena.StepSeconds(70f / StepsPerSecond);
        Assert.InRange(Vector2.Distance(atWall, boar.Fighter.Feet), 0f, 0.05f);
        Assert.IsNotType<WarnPart>(boar.Fighter.Part);

        arena.StepSeconds(1.5f);
        Assert.InRange(Vector2.Distance(atWall, boar.Fighter.Feet), 0.1f, 9f);
    }

    [Fact]
    public void ASwingSweepsTheSpitOfAToadAway()
    {
        (TrialArena arena, Enemy toad) = Start("toad");
        arena.StepUntil(() => FindAttack(arena, toad) is Vector2 attack && Vector2.Distance(attack, arena.Hero.Feet) < 1.7f);
        arena.Step(new HeroWish(Vector2.Normalize(toad.Fighter.Feet - arena.Hero.Feet) * 0.01f, "swing"));
        arena.StepSeconds(0.5f);

        Assert.Equal((5, 0), (arena.Hero.Health, arena.Fight.Shots.Length));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WhoeverRunsFarEnoughIsLeftAlone(string kind)
    {
        (TrialArena arena, Enemy enemy) = Start(kind, columns: 60, rows: 3, hero: new Vector2(13.5f, 1f), opponent: new Vector2(10.5f, 1f));
        Vector2 home = enemy.Fighter.Feet;
        arena.StepUntil(() => enemy.Activity == EnemyActivity.Following);
        arena.StepSeconds(9f, new HeroWish(Vector2.UnitX));
        Assert.NotEqual(EnemyActivity.Following, enemy.Activity);

        arena.StepSeconds(25f);
        Assert.InRange(Vector2.Distance(enemy.Fighter.Feet, home), 0f, 3f);
    }

    /// <summary>Puts the two on an empty field that is closed on all sides.</summary>
    private static (TrialArena Arena, Enemy Enemy) Start(
        string kind, int columns = 14, int rows = 5, Vector2? hero = null, Vector2? opponent = null, int seed = 1)
    {
        TileMap field = TestWalk.CreateField(columns, rows);
        TrialArena arena = new(field, hero ?? Hero, seed);
        return (arena, arena.Enemies.Add(kind, opponent ?? Opponent));
    }

    private static int CountStepsOfWarningLeft(Enemy enemy)
    {
        return enemy.Fighter.Part is WarnPart warn
            ? (int)MathF.Round((1f - enemy.Fighter.PartProgress) * warn.Seconds * StepsPerSecond)
            : int.MaxValue;
    }

    /// <returns>Where the thing is that hurts next, which is the spit of a toad or the enemy itself while it runs, or null.</returns>
    private static Vector2? FindAttack(TrialArena arena, Enemy enemy)
    {
        return arena.Fight.Shots.Length > 0 ? arena.Fight.Shots[0].Place
            : enemy.Fighter.Part is DashPart ? enemy.Fighter.Feet
            : null;
    }
}
