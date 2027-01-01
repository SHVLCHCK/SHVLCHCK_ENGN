// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>What beaten enemies leave, and those that come out of them.</summary>
public sealed class LeavingTests
{
    private const int StepsPerSecond = 60;
    private static readonly BoxSize Large = new() { TilesWide = 0.9f, TilesHigh = 0.6f };
    private static readonly BoxSize Small = new() { TilesWide = 0.5f, TilesHigh = 0.35f };

    private static readonly EnemiesFile File = new()
    {
        MakesRoom = new MakingRoom { TilesApart = 0.1f, TilesPerSecond = 2.5f },
        Things = new Dictionary<string, DroppedThingSettings>
        {
            ["heart"] = new() { FliesWithinTiles = 2f, TilesPerSecond = 10f, Seconds = 3f },
            ["key"] = new() { FliesWithinTiles = 0f, TilesPerSecond = 10f },
        },
        Enemies = new Dictionary<string, EnemySettings>
        {
            ["clod"] = Create(Small) with { Leaves = new EnemyLeaves { Thing = "heart", Chance = 1f } },
            ["big-clod"] = Create(Large) with { SplitsInto = new EnemySplit { Enemy = "clod", Count = 3 } },
            ["miser"] = Create(Small) with { Leaves = new EnemyLeaves { Thing = "heart", Chance = 0.25f } },
        },
    };

    private readonly Fight fight = new(StepsPerSecond);
    private readonly EnemyGroup enemies;
    private readonly Fighter hero;

    public LeavingTests()
    {
        enemies = new EnemyGroup(fight, File, map: null, new RandomNumbers(1), StepsPerSecond);
        hero = AddHero(fight, Vector2.Zero);
    }

    [Fact]
    public void AThingLiesThereUntilTheHeroIsNearAndThenFliesToHer()
    {
        DroppedThing heart = enemies.Drop("heart", new Vector2(5f, 0f));
        Step(count: 60);
        Assert.Equal((new Vector2(5f, 0f), false), (heart.Place, heart.IsFlying));
        Assert.Equal(2f / 3f, heart.TimeLeft, 2);

        hero.MoveTo(new Vector2(3.5f, 0f));
        Step(count: 1);
        Assert.True(heart.IsFlying);
        int steps = 1;

        while (enemies.PickedUp.IsEmpty)
        {
            Step(count: 1);
            Assert.InRange(++steps, 0, 15);
        }

        Assert.Equal("heart", enemies.PickedUp[0].Name);
        Assert.True(enemies.Things.IsEmpty);
        Step(count: 1);
        Assert.True(enemies.PickedUp.IsEmpty);
    }

    [Fact]
    public void AThingGoesAwayAfterItsTimeAndOneWithoutATimeStays()
    {
        enemies.Drop("heart", new Vector2(9f, 0f));
        enemies.Drop("key", new Vector2(1f, 0.2f));
        Step(count: 179);
        Assert.Equal(2, enemies.Things.Length);
        Step(count: 1);
        Assert.Equal("key", Assert.Single(enemies.Things.ToArray()).Name);
        Step(count: 600);
        Assert.Equal(1, enemies.Things.Length);

        hero.MoveTo(new Vector2(0.8f, 0f));
        Step(count: 1);
        Assert.Equal(1, enemies.PickedUp.Length);
    }

    [Fact]
    public void ABigOneBecomesSmallOnesAndEachOfThemLeavesSomething()
    {
        Enemy big = enemies.Add("big-clod", new Vector2(8f, 0f));
        Beat(big);
        Step(count: 30);
        Enemy[] small = enemies.All.ToArray();
        Assert.Equal(["clod", "clod", "clod"], small.Select(enemy => enemy.Name));
        Assert.All(small, enemy => Assert.InRange(Vector2.Distance(enemy.Fighter.Feet, new Vector2(8f, 0f)), 0f, 1.5f));
        Assert.True(enemies.Things.IsEmpty);

        foreach (Enemy enemy in small)
        {
            Beat(enemy);
        }

        Step(count: 30);
        Assert.Equal(3, enemies.Things.Length);
    }

    [Fact]
    public void ChanceDecidesWhoLeavesSomething()
    {
        for (int index = 0; index < 400; index++)
        {
            Beat(enemies.Add("miser", new Vector2(20f + index, 0f)));
        }

        Step(count: 25);
        Assert.InRange(enemies.Things.Length, 70, 130);
    }

    [Fact]
    public void SomebodyWhoIsOnlyTakenAwayLeavesNothing()
    {
        fight.Remove(enemies.Add("big-clod", new Vector2(8f, 0f)).Fighter);
        Step(count: 5);
        Assert.True(enemies.All.IsEmpty && enemies.Things.IsEmpty);
    }

    [Fact]
    public void WhoeverComesOutOfSomebodyBelongsToTheSameWave()
    {
        WavesFile file = new()
        {
            TilesFromHero = 3f,
            Waves =
            [
                new EnemyWave
                {
                    Begins = new BeginsAfterSeconds { Seconds = 0f },
                    Comes = [new WaveArrival { Enemy = "big-clod", Count = 1, From = new FromEdges() }],
                },
            ],
        };
        EnemyWaves waves = new(enemies, file, new RandomNumbers(1), StepsPerSecond);
        StepWave();
        Beat(enemies.All[0]);
        int least = int.MaxValue;

        for (int step = 0; step < 40; step++)
        {
            StepWave();
            least = Math.Min(least, waves.RemainingCount);
        }

        Assert.Equal((1, 3), (least, waves.RemainingCount));

        void StepWave()
        {
            fight.BeginStep();
            waves.Step(hero);
            enemies.Step(hero);
            fight.EndStep();
        }
    }

    [Fact]
    public void FromTheSideThingsFallToTheGround()
    {
        TileMap map = TestWalk.ReadMap("........", "........", "........", "########");
        Fight side = new(StepsPerSecond, map.IsLineFree, isSeenFromTheSide: true);
        EnemiesFile file = SideArena.File with { Things = File.Things };
        EnemyGroup group = new(side, file, map, new RandomNumbers(1), StepsPerSecond);
        Fighter runner = AddHero(side, new Vector2(1f, 1f));
        DroppedThing key = group.Drop("key", new Vector2(6f, 3f));

        for (int step = 0; step < 60; step++)
        {
            side.BeginStep();
            group.Step(runner);
            side.EndStep();
        }

        Assert.Equal(1.25f, key.Place.Y, 0.01f);
    }

    [Fact]
    public void ACrowdInWhichEverybodyLeavesSomethingMakesNoGarbage()
    {
        Play();
        GarbageCheck.AssertMakesNone(Play);

        void Play()
        {
            for (int index = 0; index < 100; index++)
            {
                Beat(enemies.Add("clod", new Vector2(10f + (index % 10), index / 10)));
            }

            Step(count: 200);
        }
    }

    private static Fighter AddHero(Fight fight, Vector2 feet)
    {
        FighterSettings settings = new() { Health = 5, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f };
        return fight.Add(FightSide.Players, settings, null, new Vector2(0.6f, 0.4f), feet);
    }

    private static EnemySettings Create(BoxSize box)
    {
        return new EnemySettings
        {
            Health = 2,
            Box = box,
            Goes = new EnemyWalk { TilesPerSecond = 0.1f, SecondsToFullSpeed = 0.1f },
            WhenHit = new WhenHit { DazedSeconds = 0.4f, StopsMove = true },
            BeatenSeconds = 0.3f,
        };
    }

    private static void Beat(Enemy enemy)
    {
        enemy.Fighter.TakeHit(new Blow(null, 0f, 100, null, null, 0f, false), Vector2.Zero);
    }

    private void Step(int count)
    {
        for (int step = 0; step < count; step++)
        {
            fight.BeginStep();
            enemies.Step(hero);
            fight.EndStep();
        }
    }
}
