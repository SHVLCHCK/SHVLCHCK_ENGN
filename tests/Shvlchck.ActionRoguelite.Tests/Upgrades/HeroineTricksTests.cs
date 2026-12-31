// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.ActionRoguelite.Tests.Upgrades;

/// <summary>The upgrades that do something new, instead of changing a number of her moves.</summary>
public sealed class HeroineTricksTests
{
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    /// <summary>Three jumps reach three more enemies, each once.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    public void ASparkJumpsAsOftenAsTheUpgradeSays(int count, int jumps)
    {
        RoomVisit visit = Begin(("jumping-sparks", count));
        Add(visit, "boar", 1.1f, 0f);
        Add(visit, "boar", 3.4f, 0f);
        Add(visit, "boar", 3.4f, -2.2f);
        Add(visit, "boar", 1f, -2.4f);

        Assert.Equal(jumps, SwingAndCount(visit, UpgradeMath.Spark));
    }

    [Fact]
    public void ARollLeavesFireThatBurns()
    {
        RoomVisit visit = Begin(("hot-heels", 1));
        visit.Step(new RoomWish(Vector2.UnitX, IsRolling: true));
        visit.Wait(24);
        Assert.InRange(visit.Fight.Clouds.Length, 3, 12);
        Vector2 behind = visit.Fight.Clouds[0].Place;
        Enemy clod = visit.Enemies.Add("big-clod", behind);
        visit.Wait(4);
        Assert.True(clod.Fighter.Health < clod.Fighter.MostHealth);
        visit.WaitUntil(() => visit.Fight.Clouds.Length == 0);
    }

    [Fact]
    public void WithoutTheUpgradeARollLeavesNothing()
    {
        RoomVisit visit = Begin();
        visit.Step(new RoomWish(Vector2.UnitX, IsRolling: true));
        visit.Wait(24);
        Assert.Equal(0, visit.Fight.Clouds.Length);
    }

    /// <summary>The card says "every fifth swing that hits".</summary>
    [Fact]
    public void TheGroundShakesWithEveryFifthSwingThatHits()
    {
        RoomVisit visit = Begin(("heavy-step", 1));
        List<int> shakes = [];
        int hits = 0;

        for (int swing = 0; swing < 30 && hits < 10; swing++)
        {
            Enemy enemy = visit.Enemies.Add("toad", visit.Heroine.Feet + new Vector2(1.1f, 0f));
            visit.Heroine.Heal(5);
            visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
            bool hasHit = false;

            for (int step = 0; step < 34; step++)
            {
                visit.Step(default);

                foreach (FightEvent happened in visit.Fight.Events)
                {
                    hasHit |= happened.Kind == FightEventKind.Hit && happened.Move == visit.Tool.Swing;

                    if (happened.Kind == FightEventKind.CloudLeft)
                    {
                        shakes.Add(hits + 1);
                    }
                }
            }

            hits += hasHit ? 1 : 0;
            visit.Heroine.TurnTo(Vector2.UnitX);
        }

        Assert.Equal([5, 10], shakes);
    }

    [Fact]
    public void BeesFlyOutOnlyWhenSomebodyIsNear()
    {
        RoomVisit visit = Begin(("apron-bees", 2));
        visit.Wait(300);
        Assert.Equal(0, visit.Fight.Shots.Length);
        Add(visit, "big-clod", 2.4f, 0f);
        visit.Step(default);
        Assert.Equal(2, visit.Fight.Shots.Length);
        Assert.All(visit.Fight.Shots.ToArray(), shot => Assert.Equal(UpgradeMath.Bee, shot.Name));
    }

    [Fact]
    public void WhoeverHurtsHerIsThrownBack()
    {
        RoomVisit visit = Begin(("prickly-scarf", 1));
        Enemy clod = Add(visit, "clod", 0.9f, 0f);
        visit.WaitUntil(() => visit.Fight.Count(FightEventKind.Hit, visit.Heroine) > 0);
        visit.Wait(3);
        Assert.True(clod.Fighter.Health < clod.Fighter.MostHealth || clod.Fighter.IsBeaten);
    }

    private static int SwingAndCount(RoomVisit visit, string shot)
    {
        int count = 0;
        visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));

        for (int step = 0; step < 90; step++)
        {
            visit.Step(default);

            foreach (FightEvent happened in visit.Fight.Events)
            {
                count += happened.Kind == FightEventKind.ShotFired && happened.Thing == shot ? 1 : 0;
            }
        }

        return count;
    }

    private static Enemy Add(RoomVisit visit, string enemy, float x, float y)
    {
        return visit.Enemies.Add(enemy, Place + new Vector2(x, y));
    }

    private static RoomVisit Begin(params (string Name, int Count)[] upgrades)
    {
        return UpgradeMathTests.Begin([.. upgrades.Where(upgrade => upgrade.Count > 0)]);
    }
}
