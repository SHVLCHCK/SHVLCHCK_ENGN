// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>A round on the green: its waves, its hearts and the badger at its end, with the real data.</summary>
public sealed class GreenRoundTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private const int WaveOfBadger = 6;
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePlayerChoosesARoundOrACrowdBeforeItBeginsAndNobodyComesBefore()
    {
        GreenField field = Create();
        Assert.Equal((true, new GreenChoice("normal", 0)), (field.IsChoosing, field.Choice));
        Step(field, 10 * StepsPerSecond);
        Assert.Equal(0, field.Enemies.All.Length);

        field.Step(new GreenWish(Vector2.Zero, Change: 1));
        Assert.Equal("hard", field.Choice.Difficulty);
        field.Step(new GreenWish(Vector2.Zero, Change: 1));
        Assert.Equal(new GreenChoice(null, 5), field.Choice);
        field.Step(new GreenWish(Vector2.Zero, Change: -1));
        field.Step(new GreenWish(Vector2.Zero, IsSwinging: true));
        Assert.Equal((false, 1, true), (field.IsChoosing, field.FightNumber, field.Waves is not null));

        // The choice stays during a round.
        field.Step(new GreenWish(Vector2.Zero, Change: -1));
        Assert.Equal("hard", field.Choice.Difficulty);
    }

    [Theory]
    [InlineData("easy")]
    [InlineData("normal")]
    [InlineData("hard")]
    public void EveryWaveOfARoundEndsAndTheBadgerComesLast(string difficulty)
    {
        GreenField field = Create(seed: 2, heroHealth: 100000);
        Begin(field, difficulty);
        GreenPlayer player = new(field);

        for (int step = 0; step < 600 * StepsPerSecond && !field.IsWon; step++)
        {
            field.Step(player.Choose());
            Assert.True(field.Waves!.Number == WaveOfBadger || !Array.Exists(field.Enemies.All.ToArray(), enemy => enemy.Name == "badger"));
        }

        Assert.True(field.IsWon, $"Wave {field.Waves!.Number} has {field.Waves.LeftCount} left.");

        // Whoever still swings does not begin the next round at once.
        field.Step(new GreenWish(Vector2.Zero, IsSwinging: true));
        Assert.Equal(1, field.FightNumber);
        Step(field, 2 * StepsPerSecond);
        field.Step(new GreenWish(Vector2.Zero, IsSwinging: true));
        Assert.Equal((2, false), (field.FightNumber, field.IsWon));
    }

    /// <summary>A player who sees everything a quarter of a second late and knows about the holes wins with the hearts that she has.</summary>
    [Theory]
    [InlineData("easy")]
    [InlineData("normal")]
    [InlineData("hard")]
    public void ASlowPlayerDrivesTheBadgerOff(string difficulty)
    {
        const int Rounds = 8;
        List<string> ends = [];

        for (int seed = 1; seed <= Rounds; seed++)
        {
            GreenField field = Create(seed, onlyBadger: true);
            Begin(field, difficulty);
            GreenPlayer player = new(field);
            int step = 0;

            for (; step < 300 * StepsPerSecond && !field.IsWon && !field.IsOver; step++)
            {
                field.Step(player.Choose());
            }

            string stage = field.Enemies.All.Length > 0 ? $"stage {field.Enemies.All[0].Fighter.Stage}" : "nobody";
            ends.Add($"{(field.IsWon ? "won" : "lost")} after {step / StepsPerSecond} s with {field.Heroine.Health} hearts, {stage}");
        }

        Assert.True(ends.Count(end => end.StartsWith("won", StringComparison.Ordinal)) >= Rounds - 2, string.Join('\n', ends));
    }

    [Fact]
    public void WithRandomKeysTheBadgerPlaysFairAndNeverHangs()
    {
        int timesStuck = 0;

        for (int seed = 1; seed <= 4; seed++)
        {
            GreenField field = Create(seed, heroHealth: 100000, onlyBadger: true);
            Begin(field, seed % 2 == 0 ? "hard" : "easy");
            StepUntilSomebodyIsThere(field);
            BossWatcher watcher = new(field.Fight, field.Map, field.Enemies.All[0], field.Moves);
            RandomNumbers random = new(seed + 50);
            GreenWish wish = default;

            for (int step = 0; step < 90 * StepsPerSecond && !field.IsWon; step++)
            {
                wish = step % 30 == 0 ? new GreenWish(PickWay(random)) : wish;
                wish = wish with { IsSwinging = random.NextBool(0.1f), IsRolling = random.NextBool(0.02f) };

                if (field.Step(wish) && field.Enemies.All.Length > 0)
                {
                    watcher.Look();
                    timesStuck += field.Fight.Events.ToArray().Count(happened => happened.Kind == FightEventKind.MoveBegan && happened.Move == "stuck");
                    Vector2 body = field.Heroine.Body;
                    Assert.False(GroundCheck.IsInsideGround(field.Map, body.X, body.Y, field.Heroine.Feet));
                }
            }
        }

        Assert.InRange(timesStuck, 1, 1000);
    }

    [Fact]
    public void OnlyTheBadgerIsCaughtByAHoleAndOnlyThenAShovelHelps()
    {
        GreenField field = Create(heroHealth: 100000, onlyBadger: true);
        Begin(field, "normal");
        StepUntilSomebodyIsThere(field);
        Fighter badger = field.Enemies.All[0].Fighter;
        GreenPlayer player = new(field);
        int hits = 0;

        for (int step = 0; step < 60 * StepsPerSecond && hits < 5; step++)
        {
            string? move = badger.Move;
            field.Step(player.Choose());

            foreach (FightEvent happened in field.Fight.Events)
            {
                if (happened.Kind == FightEventKind.Hit && happened.Fighter == badger)
                {
                    Assert.Equal("stuck", move);
                    hits++;
                }
            }
        }

        Assert.Equal(5, hits);
        Assert.DoesNotContain("stuck", field.Enemies.All.ToArray().Where(enemy => enemy.Name != "badger").SelectMany(enemy => enemy.Settings.GameBegins ?? []));
    }

    [Fact]
    public void AHeartThatSheReachesGivesHealthBack()
    {
        GreenField field = Create(heroHealth: 5);
        Begin(field, "easy");

        while (field.Heroine.Health == 5)
        {
            field.Step(default);
        }

        int health = field.Heroine.Health;
        field.Enemies.Leave("heart", field.Heroine.Feet + new Vector2(1f, 0f));
        int mostSteps = StepsPerSecond;

        while (field.Enemies.PickedUp.Length == 0 && mostSteps-- > 0)
        {
            health = Math.Min(health, field.Heroine.Health);
            field.Step(new GreenWish(Vector2.UnitX));
        }

        Assert.Equal(1, field.Enemies.PickedUp.Length);
        Assert.InRange(field.Heroine.Health, health, health + 1);
        Assert.Equal(0, field.Enemies.Things.Length);
    }

    [Fact]
    public void TheSameSeedAndKeysGiveTheSameRound()
    {
        Assert.Equal(Play(), Play());

        string Play()
        {
            GreenField field = Create(seed: 9, heroHealth: 50);
            Begin(field, "normal");
            GreenPlayer player = new(field);
            List<string> places = [];

            for (int step = 0; step < 60 * StepsPerSecond; step++)
            {
                field.Step(player.Choose());
                places.Add($"{field.Heroine.Feet} {field.Heroine.Health} {field.Waves!.Number} {field.Waves.LeftCount} {field.Enemies.Things.Length}");
            }

            return string.Join('\n', places);
        }
    }

    [Fact]
    public void ARoundMakesNoGarbage()
    {
        GreenField field = Create(heroHealth: 100000);
        Begin(field, "hard");
        Step(field, 60 * StepsPerSecond);
        GarbageCheck.AssertMakesNone(() => Step(field, 40));
    }

    private static void Begin(GreenField field, string difficulty)
    {
        while (field.Choice.Difficulty != difficulty)
        {
            field.Step(new GreenWish(Vector2.Zero, Change: difficulty == "easy" ? -1 : 1));
        }

        field.Step(new GreenWish(Vector2.Zero, IsSwinging: true));
        Assert.Equal(1, field.FightNumber);
    }

    private static void StepUntilSomebodyIsThere(GreenField field)
    {
        for (int step = 0; step < 10 * StepsPerSecond && field.Enemies.All.Length == 0; step++)
        {
            field.Step(default);
        }

        Assert.Equal(1, field.Enemies.All.Length);
    }

    private static Vector2 PickWay(RandomNumbers random)
    {
        (float sine, float cosine) = MathF.SinCos(random.NextInteger(0, 7) * MathF.PI / 4f);
        return random.NextBool(0.8f) ? new Vector2(cosine, sine) : Vector2.Zero;
    }

    private static void Step(GreenField field, int count)
    {
        for (int step = 0; step < count; step++)
        {
            field.Step(default);
        }
    }

    /// <summary>Makes the green with its real files, in which only these things are other ones.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="heroHealth">How many hits the heroine can take.</param>
    /// <param name="onlyBadger">Whether the last wave is the only one.</param>
    private GreenField Create(int seed = 1, int heroHealth = 5, bool onlyBadger = false)
    {
        string source = Path.Combine(CornerRulesTests.SourceFolder, "data", "green");
        Directory.CreateDirectory(folder.PathTo("green"));

        foreach (string file in Directory.GetFiles(source))
        {
            JsonNode root = JsonNode.Parse(File.ReadAllText(file))!;

            if (Path.GetFileName(file) == "green.json")
            {
                root["heroine"]!["health"] = heroHealth;
            }
            else if (Path.GetFileName(file) == "waves.json" && onlyBadger)
            {
                root["waves"] = new JsonArray(root["waves"]!.AsArray()[^1]!.DeepClone());
            }

            File.WriteAllText(folder.PathTo(Path.Combine("green", Path.GetFileName(file))), root.ToJsonString());
        }

        using GameData data = GameData.OpenFolder(folder.FullPath);
        return new GreenField(data, new RandomNumbers(seed), StepsPerSecond);
    }
}
