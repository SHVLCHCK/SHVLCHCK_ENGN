// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>Waves: who comes when and from where, and that each of them ends.</summary>
public sealed class WaveTests : IDisposable
{
    private const int StepsPerSecond = TestCrowd.StepsPerSecond;

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void WavesBeginAfterATimeOrWhenEverybodyIsBeaten()
    {
        (TestCrowd crowd, EnemyWaves waves) = Create(
            Wave(new BeginsAfterSeconds { Seconds = 1f }, Rats(3)),
            Wave(new BeginsAfterSeconds { Seconds = 2f }, Rats(2)),
            Wave(new BeginsWhenBeaten { Seconds = 1f }, Rats(1)));

        Assert.Equal((0, 3, 1f), (waves.Number, waves.Count, waves.SecondsUntilNext));
        Step(crowd, waves, seconds: 0.9f);
        Assert.Equal((0, 0), (waves.Number, crowd.Enemies.All.Length));

        Step(crowd, waves, seconds: 0.2f);
        Assert.Equal((1, 3, 3), (waves.Number, waves.RemainingCount, crowd.Enemies.All.Length));
        Assert.All(crowd.Enemies.All.ToArray(), rat => Assert.Equal(EnemyActivity.Following, rat.Activity));

        Step(crowd, waves, seconds: 2f);
        Assert.Equal((2, 5), (waves.Number, waves.RemainingCount));
        Assert.Equal(float.PositiveInfinity, waves.SecondsUntilNext);

        Step(crowd, waves, seconds: 5f);
        Assert.Equal(2, waves.Number);
        BeatAll(crowd, waves);
        Assert.Equal((2, 0), (waves.Number, waves.RemainingCount));
        Step(crowd, waves, seconds: 1.1f);
        Assert.Equal((3, false), (waves.Number, waves.AreOver));

        BeatAll(crowd, waves);
        Assert.True(waves.AreOver);
    }

    [Fact]
    public void TheyComeOneAfterTheOther()
    {
        (TestCrowd crowd, EnemyWaves waves) = Create(
            Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(5) with { OverSeconds = 5f, AfterSeconds = 1f }));

        Step(crowd, waves, seconds: 0.9f);
        Assert.Equal((0, 5), (crowd.Enemies.All.Length, waves.RemainingCount));

        for (int count = 1; count <= 5; count++)
        {
            Step(crowd, waves, seconds: 1f);
            Assert.Equal(count, crowd.Enemies.All.Length);
        }
    }

    [Theory]
    [InlineData(null, 10, 1f)]
    [InlineData("easy", 5, 0.8f)]
    [InlineData("hard", 15, 1.25f)]
    public void TheDifficultyChangesHowManyComeAndHowFastTheyAre(string? difficulty, int rats, float tempo)
    {
        WavesFile file = File(Wave(new BeginsAfterSeconds { Seconds = 2f }, Rats(10), Rats(1) with { Enemy = "boar" })) with
        {
            Difficulties = new Dictionary<string, WaveDifficulty>
            {
                ["easy"] = new() { HowMany = 0.5f, HowFast = 1f, Tempo = 0.8f },
                ["hard"] = new() { HowMany = 1.5f, HowFast = 2f, Tempo = 1.25f },
            },
        };
        TestCrowd crowd = new(TestWalk.CreateField(40, 40), new Vector2(20f, 20f));
        EnemyWaves waves = new(crowd.Enemies, file, new RandomNumbers(1), StepsPerSecond, difficulty);
        Assert.Equal(difficulty == "hard" ? 1f : 2f, waves.SecondsUntilNext);
        Step(crowd, waves, seconds: 2.1f);

        // Somebody who comes alone always comes alone.
        Assert.Equal(rats, crowd.Enemies.All.ToArray().Count(enemy => enemy.Name == "rat"));
        Assert.Single(crowd.Enemies.All.ToArray(), enemy => enemy.Name == "boar");
        Assert.All(crowd.Enemies.All.ToArray(), enemy => Assert.Equal(tempo, enemy.Fighter.Tempo));

        string message = Assert.Throws<ArgumentException>(
            () => new EnemyWaves(crowd.Enemies, file, new RandomNumbers(1), StepsPerSecond, "brutal")).Message;
        Assert.Contains("There is no difficulty 'brutal'. They are 'easy', 'hard'.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void NobodyAppearsInAWallBesideTheHeroOrWithoutAWayToHer()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            RandomNumbers random = new(seed);
            TileMap map = CreateRandomMap(random);
            TestCrowd crowd = new(map, PickPlace(map, random));
            WavesFile file = File(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(12), Rats(6) with { Enemy = "boar" }));
            EnemyWaves waves = new(crowd.Enemies, file, random, StepsPerSecond);
            HashSet<int> seen = [];

            for (int step = 0; step < 3 * StepsPerSecond; step++)
            {
                crowd.Fight.BeginStep();
                waves.Step(crowd.Hero);

                foreach (Enemy enemy in crowd.Enemies.All)
                {
                    if (seen.Add(enemy.Fighter.Number))
                    {
                        Vector2 feet = enemy.Fighter.Feet;
                        BoxSize box = enemy.Settings.Box;
                        Assert.False(GroundCheck.IsInsideGround(map, box.TilesWide, box.TilesHigh, feet));
                        Assert.InRange(Vector2.Distance(feet, crowd.Hero.Feet), file.TilesFromHero, 1000f);
                        Assert.True(crowd.Enemies.IsWayFree(enemy.Settings, feet, crowd.Hero));
                    }
                }

                crowd.Enemies.Step(crowd.Hero);
                crowd.Fight.EndStep();
            }
        }
    }

    [Fact]
    public void FromTheEdgesTheyComeJustOutsideOfTheView()
    {
        (TestCrowd crowd, EnemyWaves waves) = Create(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(30)));
        waves.SetView(new Vector2(20f, 20f), new Vector2(16f, 10f));
        crowd.Fight.BeginStep();
        waves.Step(crowd.Hero);

        foreach (Enemy rat in crowd.Enemies.All)
        {
            Vector2 aside = Vector2.Abs(rat.Fighter.Feet - new Vector2(20f, 20f));
            Assert.True(aside.X > 8.5f || aside.Y > 5.5f, $"{rat.Fighter.Feet} can be seen.");
            Assert.True(aside.X < 11.5f && aside.Y < 8.5f, $"{rat.Fighter.Feet} is too far away.");
        }
    }

    /// <summary>The door closes behind them, and whoever is shut in comes again from somewhere else.</summary>
    [Fact]
    public void AWaveEndsAlsoWhenSomebodyIsShutIn()
    {
        TileMap map = CreateRoomWithDoor();
        TestCrowd crowd = new(map, new Vector2(3.5f, 3.3f));
        EnemyWaves waves = new(
            crowd.Enemies, File(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(4) with { From = new FromMarks { Mark = "den" } })), new RandomNumbers(1),
            StepsPerSecond);
        Step(crowd, waves, seconds: 0.1f);
        Assert.All(crowd.Enemies.All.ToArray(), rat => Assert.InRange(rat.Fighter.Feet.X, 11f, 14f));

        map.SetShape(9, 3, TileShape.Solid);
        crowd.Enemies.UpdateAfterMapChange();
        Step(crowd, waves, seconds: 9f);
        Assert.Equal(4, waves.RemainingCount);
        Assert.All(crowd.Enemies.All.ToArray(), rat => Assert.InRange(rat.Fighter.Feet.X, 0f, 9f));

        BeatAll(crowd, waves);
        Assert.True(waves.AreOver);
    }

    [Fact]
    public void AWaveEndsAlsoWhenThereIsNoPlaceForAnybody()
    {
        TestCrowd crowd = new(TestWalk.CreateField(5, 5), new Vector2(2.5f, 2.3f));
        EnemyWaves waves = new(crowd.Enemies, File(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(3))), new RandomNumbers(1), StepsPerSecond);
        Step(crowd, waves, seconds: 9f);
        Assert.False(waves.AreOver);
        Step(crowd, waves, seconds: 2f);
        Assert.True(waves.AreOver);
        Assert.True(crowd.Enemies.All.IsEmpty);
    }

    [Fact]
    public void TheLargestWaveEndsToo()
    {
        WavesFile file = File(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(1000))) with
        {
            Difficulties = new Dictionary<string, WaveDifficulty> { ["most"] = new() { HowMany = 5f, HowFast = 5f, Tempo = 4f } },
        };
        TestCrowd crowd = new(TestWalk.CreateField(60, 60), new Vector2(30f, 30f));
        EnemyWaves waves = new(crowd.Enemies, file, new RandomNumbers(1), StepsPerSecond, "most");
        Step(crowd, waves, seconds: 0.05f);
        Assert.Equal((5000, 5000), (waves.RemainingCount, crowd.Enemies.All.Length));
        BeatAll(crowd, waves);
        Assert.True(waves.AreOver);
    }

    [Fact]
    public void TheSameNumberGivesTheSameWaves()
    {
        Assert.Equal(Play(seed: 3), Play(seed: 3));
        Assert.NotEqual(Play(seed: 3), Play(seed: 4));

        static string Play(int seed)
        {
            TileMap map = CreateRandomMap(new RandomNumbers(1));
            TestCrowd crowd = new(map, PickPlace(map, new RandomNumbers(2)), seed);
            EnemyWaves waves = new(
                crowd.Enemies, File(Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(9) with { OverSeconds = 3f })), new RandomNumbers(seed), StepsPerSecond);
            Step(crowd, waves, seconds: 6f);
            GameState state = new();
            crowd.Fight.ReportState(state.AddGroup("fight"));
            crowd.Enemies.ReportState(state.AddGroup("enemies"));
            waves.ReportState(state.AddGroup("waves"));
            return state.ToJson();
        }
    }

    [Fact]
    public void MistakesAreNamedWithTheirPlaces()
    {
        System.IO.File.WriteAllText(folder.PathTo("waves.json"), """
            {
              "formatVersion": 1,
              "tilesFromHero": 3,
              "waves": [
                {
                  "begins": { "kind": "afterSeconds", "seconds": 1 },
                  "comes": [
                    { "enemy": "wolf", "count": 1, "from": { "kind": "edges" } },
                    { "enemy": "rat", "count": 1, "from": { "kind": "marks", "mark": "cave" } }
                  ]
                },
                { "begins": { "kind": "whenBeaten", "seconds": 1 }, "comes": [] }
              ]
            }
            """);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        string message = Assert.Throws<ShvlchckException>(() => WavesFile.Load(data, "waves.json", TestCrowd.File, CreateRoomWithDoor())).Message;

        Assert.All(
            [
                "SHV20002",
                "waves.json, line 8, column 20: There is no enemy 'wolf'. The enemies are 'rat', 'boar'.",
                "waves.json, line 9, column 74: There is no mark 'cave' in the map. The marks are 'den'.",
                "Nobody comes in this wave.",
            ],
            mistake => Assert.True(message.Contains(mistake, StringComparison.Ordinal), message));
    }

    [Fact]
    public void WaitingForWavesMakesNoGarbage()
    {
        (TestCrowd crowd, EnemyWaves waves) = Create(
            Wave(new BeginsAfterSeconds { Seconds = 0f }, Rats(50)), Wave(new BeginsWhenBeaten { Seconds = 1f }, Rats(1)));
        Step(crowd, waves, seconds: 5f);
        GarbageCheck.AssertMakesNone(() => Step(crowd, waves, seconds: 5f));
    }

    private static (TestCrowd Crowd, EnemyWaves Waves) Create(params EnemyWave[] waves)
    {
        TestCrowd crowd = new(TestWalk.CreateField(40, 40), new Vector2(20f, 20f));
        return (crowd, new EnemyWaves(crowd.Enemies, File(waves), new RandomNumbers(1), StepsPerSecond));
    }

    private static WavesFile File(params EnemyWave[] waves)
    {
        return new WavesFile { TilesFromHero = 4f, Waves = waves };
    }

    private static EnemyWave Wave(WaveBeginning begins, params WaveArrival[] comes)
    {
        return new EnemyWave { Begins = begins, Comes = comes };
    }

    private static WaveArrival Rats(int count)
    {
        return new WaveArrival { Enemy = "rat", Count = count, From = new FromEdges() };
    }

    private static void Step(TestCrowd crowd, EnemyWaves waves, float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds * StepsPerSecond); step++)
        {
            StepOnce(crowd, waves);
        }
    }

    private static void StepOnce(TestCrowd crowd, EnemyWaves waves)
    {
        if (crowd.Fight.BeginStep())
        {
            waves.Step(crowd.Hero);
            crowd.Enemies.Step(crowd.Hero);
            crowd.Fight.EndStep();
        }
    }

    /// <summary>Lets everybody be beaten who is there now, and whoever comes in the next seconds.</summary>
    private static void BeatAll(TestCrowd crowd, EnemyWaves waves)
    {
        int wave = waves.Number;
        MovesFile storm = new()
        {
            Moves = new Dictionary<string, IReadOnlyList<MovePart>>
            {
                ["storm"] = [new StrikePart { Seconds = 0.1f, Damage = 1000, Area = new CircleArea { Tiles = 100f } }],
            },
        };
        FighterSettings settings = new() { Health = 1, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 0f };
        Fighter helper = crowd.Fight.Add(FightSide.Players, settings, storm, TestCrowd.HeroBody, crowd.Hero.Feet);

        for (int step = 0; step < 30 * StepsPerSecond && waves.RemainingCount > 0 && waves.Number == wave; step++)
        {
            helper.Wish("storm");
            StepOnce(crowd, waves);
        }

        crowd.Fight.Remove(helper);
    }

    private static TileMap CreateRoomWithDoor()
    {
        TileShape[,] shapes = MapDrawing.ReadShapes(
        [
            "...............",
            "..........#####",
            ".........#....#",
            ".........#....#",
            "..............#",
            ".........#....#",
            "..........#####",
            "...............",
        ]);
        return new TileMap(shapes, [new TileMark("den", 11, 3), new TileMark("den", 12, 4), new TileMark("den", 13, 3)]) { IsSolidAboveAndBelow = true };
    }

    private static TileMap CreateRandomMap(RandomNumbers random)
    {
        TileMap map = TestWalk.CreateField(26, 18);
        float wallShare = random.NextFloat(0f, 0.3f);

        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                map.SetShape(column, row, random.NextBool(wallShare) ? TileShape.Solid : TileShape.Empty);
            }
        }

        return map;
    }

    private static Vector2 PickPlace(TileMap map, RandomNumbers random)
    {
        while (true)
        {
            (int column, int row) = (random.NextInteger(0, map.Columns - 1), random.NextInteger(0, map.Rows - 1));

            if (map.GetShape(column, row) == TileShape.Empty)
            {
                return new Vector2(column + 0.5f, row + 0.3f);
            }
        }
    }
}
