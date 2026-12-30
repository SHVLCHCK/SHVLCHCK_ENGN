// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Platforming;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The boar that guards the flag of the hillside, with the real data. The hero begins at the resting place, right before it.</summary>
public sealed class HillsideBossTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>The hillside has no choice of its own, so the tempo of the group is what easy, normal and hard would be.</summary>
    [Theory]
    [InlineData(0.85f)]
    [InlineData(1f)]
    [InlineData(1.2f)]
    public void ASlowPlayerDrivesTheBoarOffAndReachesTheFlag(float tempo)
    {
        const int Runs = 8;
        List<string> ends = [];

        for (int seed = 1; seed <= Runs; seed++)
        {
            HillsideField field = Create(seed);
            field.Enemies.Tempo = tempo;
            SlowPlayer player = new(field);
            int step = 0;

            for (; step < 120 * StepsPerSecond && !field.HasReachedGoal && !field.IsOver; step++)
            {
                field.Step(player.Choose());
            }

            string stage = FindBoar(field) is Enemy boar ? $"boar in stage {boar.Fighter.Stage}" : "no boar";
            ends.Add($"{(field.HasReachedGoal ? "won" : "lost")} after {step / StepsPerSecond} s with {field.Hero.Health} hearts, {stage}, at {field.Hero.Feet}");
        }

        Assert.True(ends.Count(end => end.StartsWith("won", StringComparison.Ordinal)) >= Runs - 2, string.Join('\n', ends));
    }

    [Fact]
    public void WithRandomKeysTheBoarPlaysFairAndNeverHangs()
    {
        int lastStages = 0;

        for (int seed = 1; seed <= 6; seed++)
        {
            HillsideField field = Create(seed, health: 100000);
            RandomNumbers random = new(seed + 200);
            Enemy boar = FindBoar(field)!;
            BossWatcher watcher = new(field.Fight, field.Map, boar, field.Moves);
            HillsideWish wish = default;

            for (int step = 0; step < 90 * StepsPerSecond && !boar.Fighter.IsBeaten; step++)
            {
                if (step % 20 == 0)
                {
                    // She stays near the boar, or it would only wait for her.
                    float home = boar.Home.X - field.Hero.Feet.X;
                    float direction = MathF.Abs(home) > 6f ? MathF.Sign(home) : random.NextInteger(-1, 1);
                    wish = new HillsideWish(new PlatformerInput(direction, random.NextBool(0.4f), IsJumpHeld: random.NextBool(), 0f), random.NextBool(0.6f));
                }

                if (field.Step(wish) && boar.Activity == EnemyActivity.Following)
                {
                    watcher.Look();
                }

                wish = wish with { Movement = wish.Movement with { IsJumpPressed = false }, IsThrowing = false };
            }

            lastStages += boar.Fighter.Stage;
        }

        Assert.InRange(lastStages, 1, 6);
    }

    [Fact]
    public void TheFlagCountsOnlyWhenTheBoarIsGone()
    {
        HillsideField field = Create(health: 100000);
        RunToFlag(field);
        Assert.Equal((true, false), (field.IsGoalGuarded, field.HasReachedGoal));

        field.Fight.Remove(FindBoar(field)!.Fighter);
        Step(field, 2);
        Assert.Equal((false, true), (field.IsGoalGuarded, field.HasReachedGoal));
    }

    [Fact]
    public void WhoeverRestedBeginsThereAgainUntilTheFlagIsReached()
    {
        HillsideField field = Create(health: 2, beginsAtRestingPlace: false);
        Assert.False(field.HasRested);
        float bottom = field.Hero.Feet.X;

        field = Create(health: 1);
        Step(field, 2);
        Assert.True(field.HasRested);

        // She only runs into the pit and stands there.
        for (int step = 0; step < 60 * StepsPerSecond && !field.IsOver; step++)
        {
            bool isInPit = field.Hero.Feet.Y < field.RestingPlace.Y - 1f;
            field.Step(new HillsideWish(new PlatformerInput(isInPit ? 0f : 1f, false, false, 0f)));
        }

        Assert.True(field.IsOver, $"She is at {field.Hero.Feet}.");
        field.Step(new HillsideWish(default, IsThrowing: true));
        Assert.Equal((2, field.RestingPlace), (field.RunNumber, field.Hero.Feet));
        Assert.True(bottom < field.RestingPlace.X - 100f);
    }

    private static Enemy? FindBoar(HillsideField field)
    {
        return field.Enemies.All.ToArray().FirstOrDefault(enemy => enemy is { Name: "boar", Fighter.IsGone: false });
    }

    /// <summary>Runs to the right and jumps whenever something is in the way.</summary>
    private static void RunToFlag(HillsideField field)
    {
        for (int step = 0; step < 30 * StepsPerSecond && field.Hero.Feet.X < field.Goal.X; step++)
        {
            bool isJumping = !field.Character.IsOnGround;
            field.Step(new HillsideWish(new PlatformerInput(1f, !isJumping && step % 20 == 0, isJumping, 0f)));
        }

        Assert.True(field.Hero.Feet.X >= field.Goal.X);
    }

    private static void Step(HillsideField field, int count)
    {
        for (int step = 0; step < count; step++)
        {
            field.Step(default);
        }
    }

    /// <summary>Makes the hillside with its real files, in which she can begin at the resting place.</summary>
    private HillsideField Create(int seed = 1, int health = 4, bool beginsAtRestingPlace = true)
    {
        string source = Path.Combine(CornerRulesTests.SourceFolder, "data", "hillside");
        Directory.CreateDirectory(folder.PathTo("hillside"));

        foreach (string file in Directory.GetFiles(source))
        {
            string text = File.ReadAllText(file);

            if (Path.GetFileName(file) == "hillside.json")
            {
                JsonNode root = JsonNode.Parse(text)!;
                root["hero"]!["health"] = health;

                if (beginsAtRestingPlace)
                {
                    JsonArray rows = root["map"]!["rows"]!.AsArray();

                    for (int row = 0; row < rows.Count; row++)
                    {
                        rows[row] = ((string)rows[row]!).Replace('S', '.').Replace("C.", "CS", StringComparison.Ordinal);
                    }
                }

                text = root.ToJsonString();
            }

            File.WriteAllText(folder.PathTo(Path.Combine("hillside", Path.GetFileName(file))), text);
        }

        using GameData data = GameData.OpenFolder(folder.FullPath);
        return new HillsideField(data, new RandomNumbers(seed), StepsPerSecond);
    }
}
