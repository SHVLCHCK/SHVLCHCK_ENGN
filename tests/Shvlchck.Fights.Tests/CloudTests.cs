// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Clouds that grow, hurt for a while and go away.</summary>
public sealed class CloudTests
{
    private static readonly LeavePart Leave = new() { Seconds = 0.1f, Cloud = "stink" };

    [Fact]
    public void ACloudHurtsOnlyAfterItHasGrownAndThenNowAndThen()
    {
        Fight fight = TestFight.Create();
        Fighter badger = Add(fight, FightSide.Enemies, TestShots.Stink, 0f);
        Fighter hero = Add(fight, FightSide.Players, TestShots.Stink, 1f);
        badger.Wish("attack");
        fight.Step(4);
        Assert.Equal((10, 0.8f), (hero.Health, fight.Clouds[0].Growth));

        fight.Step();
        Assert.Equal((9, 1f), (hero.Health, fight.Clouds[0].Growth));
        fight.Step(9);
        Assert.Equal(9, hero.Health);
        fight.Step();
        Assert.Equal(8, hero.Health);

        // It stays for two seconds after it has grown.
        fight.Step(10);
        Assert.Equal((1, 7), (fight.Clouds.Length, hero.Health));
        fight.Step();
        Assert.Equal((0, 10), (fight.Clouds.Length, badger.Health));
    }

    [Fact]
    public void TheOldestGoesWhenThereAreTooMany()
    {
        Fight fight = TestFight.Create();
        Fighter badger = Add(fight, FightSide.Enemies, TestShots.Stink with { MostAtOnce = 2, Seconds = 60f }, 0f);

        for (int count = 0; count < 4; count++)
        {
            badger.Wish("attack");
            fight.Step(2);
            Assert.InRange(fight.Clouds.Length, 1, 2);
        }

        Assert.Equal([3, 4], fight.Clouds.ToArray().Select(cloud => cloud.Number));
    }

    [Fact]
    public void AShotCanLeaveACloudWhereItEnds()
    {
        Fight fight = TestFight.Create();
        MovesFile moves = TestShots.With(
            TestShots.Spit with { Leaves = "stink" }, TestShots.Stink, new ShootPart { Seconds = 0.1f, Shot = "spit" });
        Fighter toad = fight.Add(FightSide.Enemies, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        toad.TurnTo(TestFight.Right);
        toad.Wish("attack");
        fight.Step(5);

        Assert.Equal(1, fight.Count(FightEventKind.CloudLeft));
        Assert.Equal(5f, fight.Clouds[0].Place.X, 3);
    }

    [Fact]
    public void AWallProtects()
    {
        Fight fight = TestFight.Create((from, to) => from.X < 0.4f == to.X < 0.4f);
        Fighter badger = Add(fight, FightSide.Enemies, TestShots.Stink, 0f);
        Fighter behindWall = Add(fight, FightSide.Players, TestShots.Stink, 1.2f);
        badger.Wish("attack");
        fight.Step(12);
        Assert.Equal(10, behindWall.Health);
    }

    private static Fighter Add(Fight fight, FightSide side, CloudSettings stink, float x)
    {
        return fight.Add(side, TestFight.Settings, TestShots.With(TestShots.Spit, stink, Leave), TestFight.Body, new Vector2(x, 0f));
    }
}
