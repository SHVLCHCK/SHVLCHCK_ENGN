// 270101_code
// 270101_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>Bosses with stages: the badger, the robot and the landlord of the trials.</summary>
public sealed class BossTests
{
    private const int StepsPerSecond = TrialArena.StepsPerSecond;

    /// <summary>The numbers that the game Deep Sett itself had. Players know the badger with these.</summary>
    private static readonly string BadgerOfDeepSett = Path.Combine(AppContext.BaseDirectory, "Trials", "deep-sett-badger.json");

    [Fact]
    public void ABossBeginsEachStageWithItsRoarAndThenDoesItsMovesInOrder()
    {
        TrialArena arena = CreateArena("badger");
        Enemy badger = arena.Enemies.Add("badger", new Vector2(12f, 8f));

        Assert.Equal(["roar", "charge", "charge", "dig", "charge"], WatchMoves(arena, count: 5));
        HitUntilNextStage(arena, badger);
        Assert.Equal(["roar", "dig", "charge", "charge", "dig"], WatchMoves(arena, count: 5));
        HitUntilNextStage(arena, badger);
        Assert.Equal(["roar", "dig-and-stink", "charge", "dig-and-stink"], WatchMoves(arena, count: 4));
    }

    /// <summary>The engine has one tempo for each stage, and Deep Sett had a number for everything. Both must feel the same.</summary>
    [Fact]
    public void TheBadgerOfTheTrialHasTheTimesOfDeepSett()
    {
        using JsonDocument deepSett = JsonDocument.Parse(File.ReadAllText(BadgerOfDeepSett));
        JsonElement root = deepSett.RootElement;
        EnemiesFile file = TrialArena.LoadEnemies("badger");
        EnemySettings badger = file.GetEnemy("badger");
        JsonElement[] stages = [.. root.GetProperty("stages").EnumerateArray()];
        Assert.Equal(stages.Length, badger.Stages!.Count);

        for (int index = 0; index < stages.Length; index++)
        {
            (JsonElement old, BossStage stage) = (stages[index], badger.Stages[index]);
            float tempo = badger.GetTempo(index);
            MovePart[] charge = [.. file.Moves!.GetMove("charge")];
            MovePart[] dig = [.. file.Moves.GetMove("dig")];
            DashPart dash = (DashPart)charge[1];

            Assert.Equal(old.GetProperty("hits").GetInt32(), stage.Health);
            Assert.Equal(old.GetProperty("secondsBetweenAttacks").GetSingle(), stage.SecondsBetweenMoves);
            Assert.Equal(
                old.GetProperty("attacks").EnumerateArray().Select(attack => attack.GetString()),
                stage.Moves.Select(move => move.Replace("-and-stink", "", StringComparison.Ordinal)));
            Assert.Equal(old.GetProperty("leavesClouds").GetBoolean(), stage.Moves.Contains("dig-and-stink"));
            Assert.Equal(old.GetProperty("secondsOfChargeWarning").GetSingle(), charge[0].GetSeconds(tempo), 0.03f);
            Assert.Equal(old.GetProperty("secondsOfBurstWarning").GetSingle(), dig[2].GetSeconds(tempo), 0.03f);
            Assert.InRange(dash.Tiles / dash.GetSeconds(tempo) / old.GetProperty("tilesPerSecondOfCharge").GetSingle(), 0.9f, 1.12f);
            Assert.InRange(
                file.Moves.GetMove("stuck")[0].GetSeconds(tempo) / old.GetProperty("secondsStuckInHole").GetSingle(), 1f, 1.2f);
        }
    }

    [Fact]
    public void OnlyWhatTheGameOpensHelpsAgainstTheBadger()
    {
        TrialArena arena = CreateArena("badger");
        Enemy badger = arena.Enemies.Add("badger", new Vector2(12f, 8f));
        int health = badger.Fighter.Health;
        bool wasBlocked = false;

        for (int step = 0; step < 10 * StepsPerSecond; step++)
        {
            SwingAt(arena, badger, seconds: 1f / StepsPerSecond);
            wasBlocked |= arena.Fight.Events.ToArray().Any(happened => happened.Kind == FightEventKind.Blocked);
        }

        Assert.True(wasBlocked);
        Assert.Equal(health, badger.Fighter.Health);

        badger.Fighter.Interrupt("stuck");
        SwingAt(arena, badger, seconds: 3f);
        Assert.True(badger.Fighter.Stage > 0 || badger.Fighter.Health < health);
    }

    [Fact]
    public void TheTempoOfTheGroupMultipliesTheOneOfTheStage()
    {
        TrialArena arena = CreateArena("badger");
        arena.Enemies.Tempo = 0.8f;
        Enemy badger = arena.Enemies.Add("badger", new Vector2(12f, 8f));
        HitUntilNextStage(arena, badger);
        arena.StepUntil(() => badger.Fighter.Move == "roar");
        Assert.Equal(0.8f * 1.15f, badger.Fighter.Tempo, 5);

        arena.Enemies.Tempo = 1.2f;
        Assert.Equal(1.2f * 1.15f, badger.Fighter.Tempo, 5);
    }

    /// <summary>The bar of a boss shall show the one who still fights, and the empty bar only when nobody else is there.</summary>
    [Fact]
    public void TheBossWhoIsAfterTheHeroIsFoundAndABeatenOneOnlyWhenHeIsTheLast()
    {
        TrialArena arena = CreateArena("badger", heroHealth: 100000);
        Assert.Null(arena.Enemies.FollowingBoss);
        Enemy first = arena.Enemies.Add("badger", new Vector2(12f, 8f));
        arena.StepSeconds(1f);
        Assert.Same(first, arena.Enemies.FollowingBoss);

        while (!first.Fighter.IsBeaten)
        {
            if (first.Fighter.Move != "stuck")
            {
                first.Fighter.Interrupt("stuck");
            }

            SwingAt(arena, first, seconds: 1f / StepsPerSecond);
        }

        Assert.Same(first, arena.Enemies.FollowingBoss);
        Enemy second = arena.Enemies.Add("badger", arena.Hero.Feet + new Vector2(2f, 0f));
        arena.StepSeconds(0.1f);
        Assert.False(first.Fighter.IsGone);
        Assert.Same(second, arena.Enemies.FollowingBoss);
        arena.Fight.Remove(second.Fighter);
        arena.StepSeconds(1f / StepsPerSecond);
        Assert.Same(first, arena.Enemies.FollowingBoss);
    }

    [Fact]
    public void ChancePicksTheMovesWhenTheFileSaysSo()
    {
        EnemiesFile file = TrialArena.LoadEnemies("badger");
        EnemySettings badger = file.GetEnemy("badger");
        BossStage stage = badger.Stages![0] with { PicksByChance = true, Moves = ["charge", "dig"], SecondsBetweenMoves = 0.1f };
        file = file with { Enemies = new Dictionary<string, EnemySettings> { ["badger"] = badger with { Stages = [stage] } } };
        TrialArena arena = CreateArena(file);
        arena.Enemies.Add("badger", new Vector2(12f, 8f));
        string[] moves = [.. WatchMoves(arena, count: 13).Skip(1)];

        Assert.Contains("dig", moves);
        Assert.Contains("charge", moves);
        Assert.Contains(moves.Zip(moves.Skip(1)), pair => pair.First == pair.Second);
    }

    [Fact]
    public void ABossCallsOthersButNeverMoreThanItMay()
    {
        TrialArena arena = CreateArena("landlord", heroHealth: 100000);
        arena.Enemies.Add("landlord", new Vector2(12f, 8f)).Fighter.Interrupt("call-clods");
        int most = 0;

        for (int call = 0; call < 6; call++)
        {
            arena.StepSeconds(3f);
            arena.Enemies.All[0].Fighter.Interrupt("call-clods");
            most = Math.Max(most, arena.Enemies.All.Length - 1);
        }

        Assert.Equal(40, most);
    }

    [Fact]
    public void TheRobotLandsOnTheHero()
    {
        (Fight fight, EnemyGroup enemies, Fighter hero, TileMap map) = CreateSideFight("robot-boss", seed: 1);
        Enemy robot = enemies.Add("blade-robot", new Vector2(20f, 1f));
        float farthest = 0f;

        for (int step = 0; step < 4 * StepsPerSecond && !(robot.Fighter.Part is RestPart && robot.Fighter.Move == "leap-over"); step++)
        {
            StepFromTheSide(fight, enemies, hero);
            farthest = MathF.Max(farthest, robot.Fighter.Feet.Y);
        }

        Assert.Equal(hero.Feet.X, robot.Fighter.Feet.X, 0.3f);
        Assert.InRange(farthest, 4f, 5.1f);
        Assert.False(GroundCheck.IsInsideGround(map, 1.4f, 1.6f, robot.Fighter.Feet));
    }

    /// <summary>
    /// Somebody presses keys at random. Nobody gets into a wall, nothing hurts without its full warning, no attack hits twice, and the boss
    /// always goes on.
    /// </summary>
    [Theory]
    [InlineData("badger", "badger")]
    [InlineData("landlord", "landlord")]
    public void WithRandomKeysNoStageHangs(string file, string boss)
    {
        Parallel.For(0, 12, round =>
        {
            Core.RandomNumbers random = new(500 + round);
            TrialArena arena = CreateArena(file, heroHealth: 100000, seed: round, hasStones: true);
            arena.Enemies.Tempo = 0.8f + (round % 3 * 0.25f);
            Enemy enemy = arena.Enemies.Add(boss, new Vector2(12f, 8f));
            BossWatcher watcher = new(arena.Fight, arena.Map, enemy, enemy.Fighter.Moves!);
            HeroWish wish = default;

            for (int step = 0; step < 60 * StepsPerSecond && !enemy.Fighter.IsBeaten; step++)
            {
                wish = step % 25 == 0 ? new HeroWish(PickWay(random)) : wish with { Move = null };
                wish = random.NextBool(0.05f) ? wish with { Move = random.NextBool() ? "swing" : "roll" } : wish;

                if (random.NextBool(0.002f) && file == "badger")
                {
                    enemy.Fighter.Interrupt("stuck");
                }

                if (arena.Step(wish))
                {
                    watcher.Look();
                }
            }
        });
    }

    [Fact]
    public void WithRandomPlacesTheRobotNeverHangs()
    {
        Parallel.For(0, 12, round =>
        {
            Core.RandomNumbers random = new(900 + round);
            (Fight fight, EnemyGroup enemies, Fighter hero, TileMap map) = CreateSideFight("robot-boss", seed: round);
            Enemy robot = enemies.Add("blade-robot", new Vector2(20f, 1f));
            BossWatcher watcher = new(fight, map, robot, robot.Fighter.Moves!);

            for (int step = 0; step < 60 * StepsPerSecond; step++)
            {
                if (step % 70 == 0)
                {
                    hero.MoveTo(new Vector2(random.NextFloat(2f, 26f), 1f));
                }

                StepFromTheSide(fight, enemies, hero);
                watcher.Look();
            }
        });
    }

    private static TrialArena CreateArena(string file, int heroHealth = 100000, int seed = 1, bool hasStones = false)
    {
        return CreateArena(TrialArena.LoadEnemies(file), heroHealth, seed, hasStones);
    }

    private static TrialArena CreateArena(EnemiesFile file, int heroHealth = 100000, int seed = 1, bool hasStones = false)
    {
        TileMap map = TestWalk.CreateField(24, 16);

        if (hasStones)
        {
            map.SetShape(6, 5, TileShape.Solid);
            map.SetShape(17, 11, TileShape.Solid);
            map.SetShape(17, 10, TileShape.Solid);
        }

        return new TrialArena(map, hero: new Vector2(7f, 8f), seed, heroHealth, file, safeSeconds: 0.5f);
    }

    private static (Fight Fight, EnemyGroup Enemies, Fighter Hero, TileMap Map) CreateSideFight(string file, int seed)
    {
        TileMap map = TestWalk.CreateField(28, 14);

        for (int column = 0; column < map.Columns; column++)
        {
            map.SetShape(column, 0, TileShape.Solid);
        }

        Fight fight = new(StepsPerSecond, map.IsLineFree, isSeenFromTheSide: true);
        EnemyGroup enemies = new(fight, TrialArena.LoadEnemies(file), map, new Core.RandomNumbers(seed), StepsPerSecond);
        FighterSettings settings = new()
        {
            Health = 1000000, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false, SafeSeconds = 0.4f }, BeatenSeconds = 1f,
        };
        Fighter hero = fight.Add(FightSide.Players, settings, null, new Vector2(0.6f, 1.8f), new Vector2(8f, 1f));
        return (fight, enemies, hero, map);
    }

    private static void StepFromTheSide(Fight fight, EnemyGroup enemies, Fighter hero)
    {
        if (fight.BeginStep())
        {
            enemies.Step(hero);
            fight.EndStep();
        }
    }

    private static List<string> WatchMoves(TrialArena arena, int count)
    {
        List<string> moves = [];
        arena.StepUntil(
            () =>
            {
                foreach (FightEvent happened in arena.Fight.Events)
                {
                    if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter != arena.Hero)
                    {
                        moves.Add(happened.Move!);
                    }
                }

                return moves.Count >= count;
            },
            mostSeconds: 60f);
        return moves;
    }

    /// <summary>Uses up the health of a stage, without a player who would need to know how.</summary>
    private static void HitUntilNextStage(TrialArena arena, Enemy boss)
    {
        int stage = boss.Fighter.Stage;

        for (int step = 0; step < 60 * StepsPerSecond && boss.Fighter.Stage == stage; step++)
        {
            if (boss.Fighter.Move != "stuck")
            {
                boss.Fighter.Interrupt("stuck");
            }

            SwingAt(arena, boss, seconds: 1f / StepsPerSecond);
        }

        Assert.Equal(stage + 1, boss.Fighter.Stage);
    }

    private static void SwingAt(TrialArena arena, Enemy boss, float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Vector2 way = boss.Fighter.Middle - arena.Hero.Middle;
            arena.Step(new HeroWish(way.Length() > 0.01f ? Vector2.Normalize(way) : Vector2.UnitX, "swing"));
        }
    }

    private static Vector2 PickWay(Core.RandomNumbers random)
    {
        (float sine, float cosine) = MathF.SinCos(random.NextInteger(0, 7) * MathF.PI / 4f);
        return random.NextBool(0.8f) ? new Vector2(cosine, sine) : Vector2.Zero;
    }
}
