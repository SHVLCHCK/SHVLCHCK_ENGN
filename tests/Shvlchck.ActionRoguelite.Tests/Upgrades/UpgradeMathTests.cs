// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.ActionRoguelite.Tests.Upgrades;

/// <summary>Each upgrade does what its sentence says. The fight itself measures it, not the numbers of the file.</summary>
public sealed class UpgradeMathTests
{
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    [Fact]
    public void WithoutUpgradesNothingChanges()
    {
        FightFiles files = Load();
        FightFiles same = With(files);
        Assert.Equal(files.Moves.GetMove("shovel-swing").Select(part => part.Seconds), same.Moves.GetMove("shovel-swing").Select(part => part.Seconds));
        Assert.Equal((files.Fight.Heroine.Health, files.Heroine.Walk.TilesPerSecond), (same.Fight.Heroine.Health, same.Heroine.Walk.TilesPerSecond));
    }

    /// <summary>The files stay as they are, so the next night begins without the upgrades of this one.</summary>
    [Fact]
    public void TheFilesStayAsTheyAre()
    {
        FightFiles files = Load();
        string before = Describe(files);
        FightFiles changed = With(files, [.. files.Upgrades.Upgrades.Select(upgrade => (upgrade.Key, upgrade.Value.Most))]);
        Assert.Equal(before, Describe(files));
        Assert.NotEqual(before, Describe(changed));
    }

    [Fact]
    public void EveryNumberHasItsReasonsAndStaysWithinItsLimit()
    {
        FightFiles files = Load();
        RandomNumbers random = new(5);

        for (int round = 0; round < 300; round++)
        {
            Dictionary<string, int> owned = files.Upgrades.Upgrades.ToDictionary(upgrade => upgrade.Key, upgrade => random.NextInteger(0, upgrade.Value.Most));

            foreach ((string name, NumberResult number) in UpgradeMath.CountNumbers(files.Upgrades, owned))
            {
                ShownNumber settings = files.Upgrades.Numbers[name];
                Assert.InRange(number.Value, settings.Least, settings.Most);
                Assert.Equal(number.Value != number.Start, number.Reasons.Count > 0);
            }
        }
    }

    [Fact]
    public void ALongerHandleReachesFarther()
    {
        Assert.True(FindFarthest(("longer-handle", 3)) > FindFarthest() + 0.4f);

        static float FindFarthest(params (string, int)[] upgrades)
        {
            return Enumerable.Range(10, 40).Select(tenths => tenths / 10f).TakeWhile(tiles => Hits(new Vector2(tiles, 0f), upgrades)).Last();
        }
    }

    [Fact]
    public void BroadShouldersHitWhoeverStandsAside()
    {
        Assert.True(FindWidest(("broad-shoulders", 2)) > FindWidest() + 20);

        static int FindWidest(params (string, int)[] upgrades)
        {
            return Enumerable.Range(0, 36).Select(count => count * 5).TakeWhile(degrees =>
                Hits(Vector2.Transform(Vector2.UnitX * 1.4f, Matrix3x2.CreateRotation(-degrees * MathF.PI / 180f)), upgrades)).Last();
        }
    }

    [Fact]
    public void AFreshEdgeDoesMoreDamage()
    {
        Assert.Equal(FindDamage() + 2, FindDamage(("fresh-edge", 2)));

        static int FindDamage(params (string, int)[] upgrades)
        {
            RoomVisit visit = Begin(upgrades);
            Enemy clod = visit.Enemies.Add("big-clod", Place + new Vector2(1.1f, 0f));
            Swing(visit, 30);
            return clod.Fighter.MostHealth - clod.Fighter.Health;
        }
    }

    [Theory]
    [InlineData("shovel")]
    [InlineData("pickaxe")]
    public void LightWristsSwingFaster(string tool)
    {
        Assert.True(CountSwingSteps(tool, ("light-wrists", 3)) < CountSwingSteps(tool) * 0.8f);
    }

    [Fact]
    public void StrongArmsThrowFartherBack()
    {
        Assert.True(FindPush(("strong-arms", 2)) > FindPush() * 1.3f, $"{FindPush(("strong-arms", 2))} instead of {FindPush()}");

        static float FindPush(params (string, int)[] upgrades)
        {
            RoomVisit visit = Begin(upgrades);
            Enemy toad = visit.Enemies.Add("toad", Place + new Vector2(1f, 0f));
            float farthest = 0f;
            visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));

            for (int step = 0; step < 40; step++)
            {
                visit.Step(default);
                farthest = MathF.Max(farthest, toad.Fighter.Feet.X - Place.X - 1f);
            }

            return farthest;
        }
    }

    [Fact]
    public void GoodBootsRunFaster()
    {
        Assert.True(FindWay(default, ("good-boots", 3)) > FindWay(default) * 1.15f);
    }

    [Fact]
    public void ASomersaultRollsFarther()
    {
        RoomWish roll = new(-Vector2.UnitX, IsRolling: true);
        Assert.True(FindWay(roll, ("somersault", 2)) > FindWay(roll) * 1.2f, $"{FindWay(roll, ("somersault", 2))} instead of {FindWay(roll)}");
    }

    [Fact]
    public void ASecondBreakfastGivesHearts()
    {
        Assert.Equal(Begin().Heroine.MostHealth + 3, Begin(("second-breakfast", 3)).Heroine.Health);
    }

    [Fact]
    public void AMagnetPullsFromFartherAway()
    {
        Assert.Equal(0, Count());
        Assert.Equal(1, Count(("magnet", 2)));

        static int Count(params (string, int)[] upgrades)
        {
            RoomVisit visit = Begin(upgrades);
            visit.Enemies.Drop(RoomVisit.Brick, visit.Heroine.Middle + new Vector2(4f, 0f));
            visit.Wait(120);
            return visit.BrickCount;
        }
    }

    [Fact]
    public void DeepHolesHoldLonger()
    {
        Assert.True(CountSteps(("deep-holes", 2)) > CountSteps() * 1.6f);

        static int CountSteps(params (string, int)[] upgrades)
        {
            FightFiles files = With(Load(), upgrades);
            return (int)(files.Moves.GetMove(files.Fight.Holes.Begins)[0].Seconds * TestRoom.StepsPerSecond);
        }
    }

    [Theory]
    [InlineData("one-more-jar", 2, 2)]
    public void OneMoreJarIsThere(string name, int count, int more)
    {
        Assert.Equal(Begin().JarsLeft + more, Begin((name, count)).JarsLeft);
    }

    private static bool Hits(Vector2 from, params (string, int)[] upgrades)
    {
        RoomVisit visit = Begin(upgrades);
        Enemy enemy = visit.Enemies.Add("big-clod", Place + from);
        Swing(visit, 26);
        return enemy.Fighter.Health < enemy.Fighter.MostHealth;
    }

    private static void Swing(RoomVisit visit, int steps)
    {
        visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
        visit.Wait(steps);
    }

    private static int CountSwingSteps(string tool, params (string, int)[] upgrades)
    {
        RoomVisit visit = Begin(upgrades);

        while (visit.Tool.Name != tool)
        {
            visit.Step(new RoomWish(default, IsChangingTool: true));
        }

        visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
        return visit.WaitUntil(() => visit.Heroine.Move is null);
    }

    private static float FindWay(RoomWish wish, params (string, int)[] upgrades)
    {
        RoomVisit visit = Begin(upgrades);
        Vector2 from = visit.Feet;

        for (int step = 0; step < 60; step++)
        {
            visit.Step(wish.IsRolling ? (step == 0 ? wish : default) : new RoomWish(Vector2.UnitX));
        }

        return Vector2.Distance(from, visit.Feet);
    }

    internal static RoomVisit Begin(params (string Name, int Count)[] upgrades)
    {
        return BeginAt(Place, upgrades);
    }

    internal static RoomVisit BeginAt(Vector2 start, params (string Name, int Count)[] upgrades)
    {
        RoomVisit visit = TestRoom.BeginAlone(change: files => With(files, upgrades));
        visit.WalkTo(start);
        return visit;
    }

    internal static FightFiles With(FightFiles files, params (string Name, int Count)[] upgrades)
    {
        return UpgradeMath.Apply(files, upgrades.ToDictionary(upgrade => upgrade.Name, upgrade => upgrade.Count));
    }

    internal static FightFiles Load()
    {
        using GameData data = TestRoom.OpenGame();
        return FightFiles.Load(data);
    }

    private static string Describe(FightFiles files)
    {
        return string.Join('\n', files.Moves.Moves.Select(move => $"{move.Key}: {string.Join(' ', move.Value)}"))
            + $"{files.Fight.Heroine.Health} {files.Heroine.Walk.TilesPerSecond} {string.Join(' ', files.Moves.Clouds!.Values)} {string.Join(' ', files.Moves.Shots!.Values)}";
    }
}
