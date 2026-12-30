// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Platforming;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The rules of the hillside, with its real data.</summary>
public sealed class HillsideFieldTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private static readonly string DataFolder = Path.Combine(CornerRulesTests.SourceFolder, "data", "hillside");
    private readonly TemporaryFolder folder = new();
    private static readonly string[] Kinds = ["beetle", "frog", "bee", "toad", "boar"];

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void EveryKindOfEnemyIsThereAndTheHeroStandsAtTheBeginning()
    {
        HillsideField field = Create();
        Assert.Equal(Kinds.Order(), field.Enemies.All.ToArray().Select(enemy => enemy.Name).Distinct().Order());
        Step(field, StepsPerSecond);
        Assert.True(field.Character.IsOnGround);
        Assert.False(field.HasReachedGoal);
    }

    /// <summary>Runs, jumps and throws by chance, for ten minutes in all.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RandomPlayNeverLeadsIntoAWallOrOutOfTheLevel(int seed)
    {
        const int Seconds = 150;
        HillsideField field = Create(seed);
        RandomNumbers random = new(seed + 100);
        HillsideWish wish = default;
        Dictionary<int, int> warnedSteps = [];
        int hurts = 0;
        int stepsSinceHurt = int.MaxValue / 2;
        int run = field.RunNumber;

        for (int step = 0; step < Seconds * StepsPerSecond; step++)
        {
            if (step % 15 == 0)
            {
                wish = ChooseByChance(random);
            }

            field.Step(wish);
            wish = wish with { Movement = wish.Movement with { IsJumpPressed = false }, IsThrowing = false };

            if (run != field.RunNumber)
            {
                run = field.RunNumber;
                warnedSteps.Clear();
                stepsSinceHurt = int.MaxValue / 2;
            }

            CheckPlaces(field);
            CountWarnings(field, warnedSteps);

            stepsSinceHurt++;

            if (!field.IsOver && IsHurt(field))
            {
                Assert.True(stepsSinceHurt > 1.2f * StepsPerSecond, "Something hit her twice.");
                stepsSinceHurt = 0;
                hurts++;
            }
        }

        Assert.InRange(hurts, 1, 1000);
        Assert.InRange(field.RunNumber, 1, 100);
    }

    [Fact]
    public void AToadWarnsFullyBeforeEveryShot()
    {
        HillsideField field = CreateArena("toad", tiles: 6, health: 100000);
        Fighter toad = field.Enemies.All[0].Fighter;
        int warned = 0;
        int shots = 0;

        for (int step = 0; step < 30 * StepsPerSecond; step++)
        {
            field.Step(default);
            warned += toad.Part is WarnPart ? 1 : 0;

            foreach (FightEvent happened in field.Fight.Events)
            {
                if (happened.Kind == FightEventKind.ShotFired)
                {
                    Assert.InRange(warned, 41, 43);
                    warned = 0;
                    shots++;
                }
            }
        }

        // Each one that hits pushes her away, until she is too far away for it.
        Assert.InRange(shots, 3, 30);
    }

    /// <summary>A clod drives off whoever is low as well as whoever is in the air, and a toad needs two.</summary>
    [Theory]
    [InlineData("beetle", 1)]
    [InlineData("frog", 1)]
    [InlineData("toad", 2)]
    public void ClodsDriveEnemiesOff(string kind, int hitsNeeded)
    {
        HillsideField field = CreateArena(kind, tiles: 3, health: 100000);
        Fighter enemy = field.Enemies.All[0].Fighter;
        int hits = 0;

        for (int step = 0; step < 10 * StepsPerSecond && !enemy.IsBeaten; step++)
        {
            float side = enemy.Feet.X - field.Hero.Feet.X;
            field.Step(new HillsideWish(new PlatformerInput(MathF.Sign(side) * 0.01f, false, false, 0f), IsThrowing: step % 20 == 0));

            foreach (FightEvent happened in field.Fight.Events)
            {
                hits += happened.Kind == FightEventKind.Hit && happened.Fighter == enemy ? 1 : 0;
            }
        }

        Assert.True(enemy.IsBeaten);
        Assert.Equal(hitsNeeded, hits);
    }

    /// <summary>Whoever stays where the beetles are is driven off, and can begin again.</summary>
    [Fact]
    public void SheIsDrivenOffAndBeginsAgain()
    {
        HillsideField field = CreateArena("beetle", tiles: 2);

        for (int step = 0; step < 120 * StepsPerSecond && !field.IsOver; step++)
        {
            field.Step(default);
        }

        Assert.True(field.IsOver);
        Assert.False(field.Step(default));
        Assert.True(field.Step(new HillsideWish(default, IsThrowing: true)));
        Assert.Equal((2, false, field.Hero.MostHealth), (field.RunNumber, field.IsOver, field.Hero.Health));
    }

    [Fact]
    public void JumpingOnABeetleDrivesItOffAndAHeldJumpBouncesHigher()
    {
        float low = BounceOnBeetle(isJumpHeld: false);
        float high = BounceOnBeetle(isJumpHeld: true);
        Assert.InRange(low, 1.2f, 2.3f);
        Assert.InRange(high, 3f, 4.2f);
    }

    /// <summary>
    /// A player who sees everything a quarter of a second late gets past each kind of enemy alone. It jumps when somebody or a shot is near,
    /// and throws at whoever is in front of it.
    /// </summary>
    [Theory]
    [InlineData("beetle")]
    [InlineData("frog")]
    [InlineData("bee")]
    [InlineData("toad")]
    public void ASlowPlayerGetsPastEachKind(string kind)
    {
        for (int seed = 1; seed <= 5; seed++)
        {
            HillsideField field = CreateArena(kind, tiles: 10, tilesUp: kind == "bee" ? 1 : 0, seed);
            Enemy enemy = field.Enemies.All[0];
            float goal = enemy.Home.X + 4f;
            SlowPlayer player = new(field);

            for (int step = 0; step < 30 * StepsPerSecond && field.Hero.Feet.X < goal; step++)
            {
                field.Step(player.Choose());
                Assert.False(field.IsOver, $"A {kind} stopped the player.");
            }

            Assert.True(field.Hero.Feet.X >= goal, $"The player did not get past the {kind}.");
        }
    }

    [Fact]
    public void TheWholeHillsideCanBeCrossed()
    {
        HillsideField field = Create(health: 100);
        SlowPlayer player = new(field);

        for (int step = 0; step < 180 * StepsPerSecond && !field.HasReachedGoal; step++)
        {
            field.Step(player.Choose());
        }

        Assert.True(field.HasReachedGoal, $"The player is at {field.Hero.Feet}.");

        // A throw at the goal does not begin a new run at once.
        field.Step(new HillsideWish(default, IsThrowing: true));
        Assert.Equal(1, field.RunNumber);
        Step(field, 2 * StepsPerSecond);
        field.Step(new HillsideWish(default, IsThrowing: true));
        Assert.Equal(2, field.RunNumber);
    }

    [Fact]
    public void TheSameSeedGivesTheSameHillside()
    {
        Assert.Equal(Play(), Play());

        string Play()
        {
            HillsideField field = Create(seed: 5);
            SlowPlayer player = new(field);
            List<string> places = [];

            for (int step = 0; step < 30 * StepsPerSecond; step++)
            {
                field.Step(player.Choose());
                places.Add($"{field.Hero.Feet} {field.Hero.Health} {field.Fight.Shots.Length}");
            }

            return string.Join('\n', places);
        }
    }

    [Fact]
    public void TheHillsideMakesNoGarbage()
    {
        HillsideField field = CreateArena("toad", tiles: 6, health: 100000);

        for (int warmUp = 0; warmUp < 5; warmUp++)
        {
            Play();
        }

        GarbageCheck.AssertMakesNone(Play);

        void Play()
        {
            for (int step = 0; step < 120; step++)
            {
                field.Step(new HillsideWish(new PlatformerInput(step < 60 ? 1f : -1f, step % 60 == 0, true, 0f), step % 20 == 0));
            }
        }
    }

    /// <summary>She goes more often to the right than to the left, so that she gets somewhere.</summary>
    private static HillsideWish ChooseByChance(RandomNumbers random)
    {
        float direction = random.NextFloat(0f, 1f) switch { < 0.2f => -1f, < 0.3f => 0f, _ => 1f };
        bool isJumping = random.NextFloat(0f, 1f) < 0.5f;
        bool isHeld = random.NextFloat(0f, 1f) < 0.7f;
        return new HillsideWish(new PlatformerInput(direction, isJumping, isHeld, 0f), IsThrowing: random.NextFloat(0f, 1f) < 0.3f);
    }

    private static bool IsHurt(HillsideField field)
    {
        foreach (FightEvent happened in field.Fight.Events)
        {
            if (happened.Kind == FightEventKind.Hit && happened.Fighter == field.Hero)
            {
                return true;
            }
        }

        return false;
    }

    private static void CheckPlaces(HillsideField field)
    {
        AssertIsInTheOpen(field, field.Hero);

        foreach (Enemy enemy in field.Enemies.All)
        {
            AssertIsInTheOpen(field, enemy.Fighter);
        }
    }

    private static void AssertIsInTheOpen(HillsideField field, Fighter fighter)
    {
        Assert.InRange(fighter.Feet.X, 0f, field.Map.Columns);
        Assert.InRange(fighter.Feet.Y, 1f, field.Map.Rows + 5f);
        Assert.NotEqual(TileShape.Solid, field.Map.GetShape((int)fighter.Middle.X, (int)fighter.Middle.Y));
    }

    /// <summary>Nobody but a toad has an attack, and each of its shots needs its full warning. A touch and a shot never hit twice at once.</summary>
    private static void CountWarnings(HillsideField field, Dictionary<int, int> warnedSteps)
    {
        foreach (Enemy enemy in field.Enemies.All)
        {
            int number = enemy.Fighter.Number;
            warnedSteps[number] = warnedSteps.GetValueOrDefault(number) + (enemy.Fighter.Part is WarnPart ? 1 : 0);
        }

        int hits = 0;

        foreach (FightEvent happened in field.Fight.Events)
        {
            if (happened.Kind == FightEventKind.ShotFired && happened.Fighter != field.Hero)
            {
                Assert.InRange(warnedSteps[happened.Fighter.Number], 41, 43);
            }

            hits += happened.Kind == FightEventKind.Hit && happened.Fighter == field.Hero ? 1 : 0;
        }

        Assert.InRange(hits, 0, 1);

        foreach (Enemy enemy in field.Enemies.All)
        {
            // A hit can end a warning, and the next one begins anew.
            warnedSteps[enemy.Fighter.Number] = enemy.Fighter.Part is WarnPart ? warnedSteps[enemy.Fighter.Number] : 0;
        }
    }

    /// <summary>Jumps on a beetle and tells how high her feet get above it.</summary>
    private float BounceOnBeetle(bool isJumpHeld)
    {
        HillsideField field = CreateArena("beetle", tiles: 3);
        Enemy beetle = field.Enemies.All[0];
        float highest = 0f;
        bool hasBounced = false;

        for (int step = 0; step < 2 * StepsPerSecond; step++)
        {
            // She jumps straight away and stays above it while it walks.
            float side = Math.Clamp((beetle.Fighter.Feet.X - field.Hero.Feet.X) * 3f, -1f, 1f);
            field.Step(new HillsideWish(new PlatformerInput(side, step == 0, isJumpHeld || !hasBounced, 0f)));
            hasBounced |= beetle.Fighter.IsBeaten;
            highest = hasBounced ? MathF.Max(highest, field.Hero.Feet.Y - beetle.Home.Y) : 0f;
        }

        Assert.True(hasBounced);
        Assert.Equal(field.Hero.MostHealth, field.Hero.Health);
        return highest;
    }

    /// <summary>Makes level ground between two walls, with the hero and one enemy, but with all other data of the hillside.</summary>
    /// <param name="kind">The enemy.</param>
    /// <param name="tiles">How far it is to the right of the hero.</param>
    /// <param name="tilesUp">How high it is above the ground.</param>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="health">How many hits the hero can take.</param>
    private HillsideField CreateArena(string kind, int tiles, int tilesUp = 0, int seed = 1, int health = 4)
    {
        const int Columns = 40;
        const int HeroColumn = 12;
        const int Rows = 16;
        char[][] rows = [.. Enumerable.Range(0, Rows).Select(row => (row < 2 ? new string('#', Columns) : $"#{new string('.', Columns - 2)}#").ToCharArray())];
        rows[2][HeroColumn] = 'S';
        rows[2][Columns - 2] = 'G';
        rows[2][Columns - 3] = 'C';
        rows[2 + tilesUp][HeroColumn + tiles] = kind switch { "beetle" => 'B', "frog" => 'F', "bee" => 'E', "boar" => 'A', _ => 'T' };
        return Create(seed, health, [.. rows.Reverse().Select(row => new string(row))]);
    }

    /// <summary>Makes the hillside with its real files, in which only these things are other ones.</summary>
    private HillsideField Create(int seed = 1, int health = 4, string[]? rows = null)
    {
        Directory.CreateDirectory(folder.PathTo("hillside"));

        foreach (string file in Directory.GetFiles(DataFolder))
        {
            string text = File.ReadAllText(file);

            if (Path.GetFileName(file) == "hillside.json")
            {
                JsonNode root = JsonNode.Parse(text)!;
                root["hero"]!["health"] = health;
                root["map"]!["rows"] = rows is null ? root["map"]!["rows"]!.DeepClone() : new JsonArray([.. rows.Select(row => JsonValue.Create(row))]);
                text = root.ToJsonString();
            }

            File.WriteAllText(folder.PathTo(Path.Combine("hillside", Path.GetFileName(file))), text);
        }

        using GameData data = GameData.OpenFolder(folder.FullPath);
        return new HillsideField(data, new RandomNumbers(seed), StepsPerSecond);
    }

    private static void Step(HillsideField field, int count)
    {
        for (int step = 0; step < count; step++)
        {
            field.Step(default);
        }
    }
}
