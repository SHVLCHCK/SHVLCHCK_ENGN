// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>Plays many fights with random keys on random ground, and checks in every step what must always be true.</summary>
public sealed class RandomFightTests
{
    private const int StepsPerSecond = TrialArena.StepsPerSecond;
    private const int Rounds = 60;
    private const int SecondsOfRound = 60;
    private static readonly string[] Kinds = ["rat", "rat", "rat", "boar", "boar", "toad", "toad"];

    /// <summary>On such small ground, nobody would otherwise ever give up.</summary>
    private static EnemiesFile GivesUpSoon { get; } = TrialArena.DeepSett with
    {
        Enemies = TrialArena.DeepSett.Enemies.ToDictionary(
            enemy => enemy.Key, enemy => enemy.Value with { Notices = new EnemyNotices { WithinTiles = 6f, GivesUpBeyondTiles = 8f } }),
    };

    [Fact]
    public void WhatMustAlwaysBeTrueIsTrueForAnHour()
    {
        int[] hits = new int[Rounds];
        int[] homecomings = new int[Rounds];

        Parallel.For(0, Rounds, round =>
        {
            RandomNumbers random = new(1000 + round);
            TrialArena arena = CreateRandomArena(random, round, file: GivesUpSoon);
            Watcher watcher = new(arena);
            PracticedPlayer player = new(arena);
            HeroWish wish = default;

            for (int step = 0; step < SecondsOfRound * StepsPerSecond; step++)
            {
                wish = step % 20 == 0 ? new HeroWish(PickWay(random)) : wish with { Move = null };
                wish = random.NextBool(0.04f) ? wish with { Move = random.NextBool() ? "swing" : "roll" } : wish;

                // In every other second somebody plays who knows how, because random keys alone hardly hit anybody.
                bool isPracticed = round % 2 == 0 && step / StepsPerSecond % 2 == 0;
                bool tookPlace = arena.Step(isPracticed ? player.Choose() : wish);

                if (tookPlace)
                {
                    watcher.Look();
                }

                KeepCompany(arena, random);
            }

            (hits[round], homecomings[round]) = (watcher.Hits, watcher.Homecomings);
        });

        // Otherwise the fights would not have tried everything out.
        Assert.InRange(hits.Sum(), 200, int.MaxValue);
        Assert.InRange(homecomings.Sum(), 50, int.MaxValue);
    }

    [Theory]
    [InlineData("rat", 3)]
    [InlineData("boar", 2)]
    [InlineData("toad", 2)]
    public void SomebodyWithTheReactionsOfAPersonWinsAndSomebodyWhoStandsLoses(string kind, int count)
    {
        int wins = 0;

        for (int seed = 0; seed < 10; seed++)
        {
            TrialArena arena = Create(seed);
            PracticedPlayer player = new(arena);

            for (int step = 0; step < 60 * StepsPerSecond && !arena.Enemies.All.IsEmpty && !arena.Hero.IsBeaten; step++)
            {
                arena.Step(player.Choose());
            }

            wins += arena.Enemies.All.IsEmpty ? 1 : 0;
            TrialArena lazy = Create(seed);
            lazy.StepUntil(() => lazy.Hero.IsBeaten, mostSeconds: 60f);
        }

        Assert.Equal(10, wins);

        TrialArena Create(int seed)
        {
            TileMap map = TestWalk.ReadMap("................", "................", ".......##.......", "................", "................", "................");
            TrialArena arena = new(map, hero: new Vector2(3f, 1.5f), seed);

            for (int index = 0; index < count; index++)
            {
                arena.Enemies.Add(kind, new Vector2(8.5f, 0.5f + (index * 1.9f)));
            }

            return arena;
        }
    }

    [Fact]
    public void TheSameNumberAndKeysGiveTheSameFightInEveryDigit()
    {
        Assert.Equal(Play(seed: 5), Play(seed: 5));
        Assert.NotEqual(Play(seed: 5), Play(seed: 6));

        static string Play(int seed)
        {
            RandomNumbers random = new(9);
            TrialArena arena = CreateRandomArena(random, seed);
            PracticedPlayer player = new(arena);

            for (int step = 0; step < 30 * StepsPerSecond; step++)
            {
                arena.Step(player.Choose());
            }

            GameState state = new();
            arena.Fight.ReportState(state);
            return state.ToJson();
        }
    }

    [Fact]
    public void FightingMakesNoGarbage()
    {
        TrialArena arena = CreateRandomArena(new RandomNumbers(3), seed: 3, health: 1000000);
        RandomNumbers random = new(4);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 20 * StepsPerSecond; step++)
            {
                arena.Step(new HeroWish(step % 60 < 30 ? new Vector2(1f, 0f) : new Vector2(-1f, 0f), random.NextBool(0.01f) ? "roll" : null));
            }
        });
    }

    private static TrialArena CreateRandomArena(RandomNumbers random, int seed, int health = 100000, EnemiesFile? file = null)
    {
        const int Columns = 30;
        const int Rows = 20;
        float wallShare = random.NextFloat(0f, 0.2f);
        TileMap map = TestWalk.CreateField(Columns, Rows);

        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                map.SetShape(column, row, random.NextBool(wallShare) ? TileShape.Solid : TileShape.Empty);
            }
        }

        TrialArena arena = new(map, PickPlace(map, random), seed, health, file);

        foreach (string kind in Kinds)
        {
            arena.Enemies.Add(kind, PickPlace(map, random));
        }

        return arena;
    }

    private static void KeepCompany(TrialArena arena, RandomNumbers random)
    {
        if (arena.Enemies.All.Length < Kinds.Length && random.NextBool(0.01f))
        {
            arena.Enemies.Add(random.Pick(Kinds), PickPlace(arena.Map, random));
        }
    }

    private static Vector2 PickPlace(TileMap map, RandomNumbers random)
    {
        while (true)
        {
            (int column, int row) = (random.NextInteger(0, map.Columns - 1), random.NextInteger(0, map.Rows - 1));

            if (map.GetShape(column, row) == TileShape.Empty)
            {
                return new Vector2(column + 0.5f, row + 0.2f);
            }
        }
    }

    private static Vector2 PickWay(RandomNumbers random)
    {
        (float sine, float cosine) = MathF.SinCos(random.NextInteger(0, 7) * MathF.PI / 4f);
        return random.NextBool(0.8f) ? new Vector2(cosine, sine) : Vector2.Zero;
    }

    /// <summary>Remembers what everybody did, and fails when something is not true that must be.</summary>
    private sealed class Watcher(TrialArena arena)
    {
        private const float MostSecondsHome = 40f;
        private const float MostSecondsOfStanding = 25f;

        private readonly Dictionary<int, Memory> memories = [];

        public int Hits { get; private set; }

        public int Homecomings { get; private set; }

        public void Look()
        {
            AssertIsOutside(arena.Hero.Feet, TrialArena.Walk.Box, "She");
            LookAtEvents();

            foreach (Enemy enemy in arena.Enemies.All)
            {
                AssertIsOutside(enemy.Fighter.Feet, enemy.Settings.Box, $"The {enemy.Name}");
                Follow(enemy, GetMemory(enemy.Fighter));
            }
        }

        private void LookAtEvents()
        {
            foreach (FightEvent happened in arena.Fight.Events)
            {
                if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter != arena.Hero)
                {
                    Memory memory = GetMemory(happened.Fighter);
                    memory.Attack++;
                    memory.StepsOfWarning = 0;
                }
                else if (happened.Kind == FightEventKind.Hit && happened.Attacker != arena.Hero)
                {
                    LookAtHit(happened, GetMemory(happened.Attacker!));
                }
            }
        }

        private void LookAtHit(FightEvent hit, Memory attacker)
        {
            WarnPart warning = arena.Enemies.All.IsEmpty ? null! : (WarnPart)TrialArena.DeepSett.Moves!.GetMove(hit.Move!)[0];
            Hits++;

            // A shot can still fly while its toad is resting. Its own warning was the last one all the same.
            Assert.True(
                attacker.StepsOfWarning >= warning.Seconds * StepsPerSecond - 1f, $"{hit.Move} hurt after {attacker.StepsOfWarning} steps of warning.");
            Assert.True(attacker.HitByAttack.Add((attacker.Attack, hit.Fighter.Number)), $"{hit.Move} hit twice.");
        }

        private void Follow(Enemy enemy, Memory memory)
        {
            memory.StepsOfWarning += enemy.Fighter.Part is WarnPart ? 1 : 0;
            memory.StepsHome = enemy.Activity == EnemyActivity.GoingHome ? memory.StepsHome + 1 : 0;
            Assert.InRange(memory.StepsHome, 0, MostSecondsHome * StepsPerSecond);

            if (memory.WasGoingHome && enemy.Activity == EnemyActivity.AtHome)
            {
                Homecomings++;
                Assert.InRange(Vector2.Distance(enemy.Fighter.Feet, enemy.Home), 0f, 3f);
            }

            memory.WasGoingHome = enemy.Activity == EnemyActivity.GoingHome;
            bool stands = Vector2.Distance(enemy.Fighter.Feet, memory.Place) < 0.1f && enemy.Fighter.Move is null;
            memory.StepsOfStanding = stands ? memory.StepsOfStanding + 1 : 0;
            memory.Place = stands ? memory.Place : enemy.Fighter.Feet;
            Assert.True(
                memory.StepsOfStanding < MostSecondsOfStanding * StepsPerSecond || !HasRoomToGo(enemy), $"The {enemy.Name} stands at {enemy.Fighter.Feet}, {enemy.Activity}.");
        }

        /// <summary>Somebody between four walls, or without a way to her, has every reason to stand.</summary>
        private bool HasRoomToGo(Enemy enemy)
        {
            WayFinder way = new(arena.Map, enemy.Settings.Box);
            way.SetGoal(arena.Hero.Center);
            return way.CountTilesLeft(enemy.Fighter.Feet) != WayFinder.NoWay;
        }

        private Memory GetMemory(Fighter fighter)
        {
            if (!memories.TryGetValue(fighter.Number, out Memory? memory))
            {
                memory = new Memory { Place = fighter.Feet };
                memories.Add(fighter.Number, memory);
            }

            return memory;
        }

        private void AssertIsOutside(Vector2 feet, BoxSize box, string who)
        {
            Assert.False(GroundCheck.IsInsideGround(arena.Map, box.TilesWide, box.TilesHigh, feet), $"{who} is in a wall at {feet}.");
        }
    }

    private sealed class Memory
    {
        public int Attack { get; set; }

        public int StepsOfWarning { get; set; }

        public int StepsHome { get; set; }

        public bool WasGoingHome { get; set; }

        public int StepsOfStanding { get; set; }

        public Vector2 Place { get; set; }

        public HashSet<(int Attack, int Target)> HitByAttack { get; } = [];
    }
}
