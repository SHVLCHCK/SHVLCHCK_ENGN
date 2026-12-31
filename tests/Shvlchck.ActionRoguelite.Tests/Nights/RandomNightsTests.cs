// 261231_code
// 261231_documentation
using System.Collections.Concurrent;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Whole nights with upgrades, tools and jars that are chosen by chance.</summary>
public sealed class RandomNightsTests(ITestOutputHelper output)
{
    private const int Nights = 36;
    private const int MostMinutes = 40;

    /// <summary>
    /// She has many hearts here, because the test asks whether every night can end, and not whether it is hard. The output says how often she was hit.
    /// </summary>
    [Fact]
    public void EveryNightEndsAndNoNumberRunsAway()
    {
        ConcurrentBag<string> lines = [];

        Parallel.For(1, Nights + 1, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) }, number =>
        {
            NightRun run = TestNight.Create(seed: number, health: TestNight.ManyHearts);
            run.Begin(number * 37);
            NightPlayer player = new(number, usesEverything: true);
            int steps = 0;
            int mostEnemies = 0;
            int mostClouds = 0;
            int mostShots = 0;
            int mostThings = 0;
            int hits = 0;

            while (!run.IsOver)
            {
                Assert.True(++steps < MostMinutes * 3600, $"Night {run.Night.Number} did not end. She is in {run.Visit.Room.FileName} at {run.Visit.Feet}, won: {run.Visit.IsWon}.");
                RoomVisit visit = run.Visit;
                int before = visit.Heroine.Health;
                run.Step(player.Decide(run));
                hits += visit.Heroine.Health < before ? 1 : 0;
                mostEnemies = Math.Max(mostEnemies, run.Visit.Enemies.All.Length);
                mostClouds = Math.Max(mostClouds, run.Visit.Fight.Clouds.Length);
                mostShots = Math.Max(mostShots, run.Visit.Fight.Shots.Length);
                mostThings = Math.Max(mostThings, run.Visit.Enemies.Things.Length);
            }

            foreach ((string name, NumberResult result) in UpgradeMath.CountNumbers(run.Visit.Files.Upgrades, run.Upgrades))
            {
                ShownNumber settings = run.Visit.Files.Upgrades.Numbers[name];
                Assert.InRange(result.Value, settings.Least, settings.Most);
            }

            Assert.All(run.Upgrades, upgrade => Assert.InRange(upgrade.Value, 1, run.Visit.Files.Upgrades.Upgrades[upgrade.Key].Most));
            Assert.InRange(run.Upgrades.Values.Sum(), 8, 25);
            Assert.InRange(run.KeptBricks, 10, 1000);
            Assert.InRange(mostEnemies, 1, 80);
            Assert.InRange(mostClouds, 0, 60);
            Assert.InRange(mostShots, 0, 60);
            Assert.InRange(mostThings, 1, 200);
            lines.Add($"night {run.Night.Number,5}: {steps / 3600f,5:0.0} min, {run.Upgrades.Values.Sum(),2} upgrades, {run.KeptBricks,3} bricks, "
                + $"hit {hits,2} times, {run.Tally.Beaten} beaten, at once {mostEnemies} enemies {mostClouds} clouds {mostShots} shots {mostThings} things");
        });

        foreach (string line in lines.Order())
        {
            output.WriteLine(line);
        }
    }

    /// <summary>All upgrades at once in the largest crowd. A new enemy is an object of its own, so everybody is there before it is measured.</summary>
    [Fact]
    public void AllUpgradesAtOnceMakeNoGarbage()
    {
        NightRun run = TestNight.Create(health: 100_000);
        using GameData data = TestRoom.OpenGame();
        FightFiles files = FightFiles.Load(data);
        run.TryRoom("wide-hall", level: 2, like: SavedNight.Begin(1) with
        {
            Upgrades = files.Upgrades.Upgrades.ToDictionary(upgrade => upgrade.Key, upgrade => upgrade.Value.Most),
        });
        int step = 0;
        Action play = () =>
        {
            for (int count = 0; count < 120; count++)
            {
                step++;
                System.Numerics.Vector2 way = step % 240 < 120 ? System.Numerics.Vector2.UnitX : -System.Numerics.Vector2.UnitX;
                run.Step(new RoomWish(way, IsRolling: step % 90 == 0, IsSwinging: step % 90 == 45));
            }
        };

        for (int time = 0; time < 40; time++)
        {
            play();
        }

        GarbageCheck.AssertMakesNone(play);
    }
}
