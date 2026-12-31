// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Upgrades;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

public sealed class JarTests
{
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    /// <summary>In tiles, as in moves.json.</summary>
    private const float ThunderReach = 3.2f;

    [Fact]
    public void AnEmptyShelfThrowsNothing()
    {
        RoomVisit visit = Begin("bees");
        int jars = visit.JarsLeft;

        for (int count = 0; count < jars; count++)
        {
            Throw(visit);
            Assert.Equal(jars - count - 1, visit.JarsLeft);
        }

        visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        Assert.Equal((0, (string?)null), (visit.JarsLeft, visit.Heroine.Move));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(2, 11)]
    public void BeesFlyOutAndFollow(int queens, int bees)
    {
        RoomVisit visit = Begin("bees", ("queen-bee", queens));
        Enemy boar = visit.Enemies.Add("boar", Place + new Vector2(3f, -1.4f));
        visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        visit.WaitUntil(() => visit.Fight.Shots.Length > 0);
        Assert.Equal(bees, visit.Fight.Shots.Length);
        visit.WaitUntil(() => boar.Fighter.Health < boar.Fighter.MostHealth);
    }

    /// <summary>Whoever stands in honey gets a shorter way than on clean ground, and is not hurt.</summary>
    [Fact]
    public void HoneySlowsAndDoesNotHurt()
    {
        Assert.True(FindWay(isInHoney: true) < FindWay(isInHoney: false) * 0.75f);

        static float FindWay(bool isInHoney)
        {
            RoomVisit visit = Begin("honey");
            Vector2 start = Place + new Vector2(5.2f, 0f);

            if (isInHoney)
            {
                Throw(visit);
                visit.WaitUntil(() => visit.Fight.Clouds.Length > 0);
                visit.Wait(12);
                start = visit.Fight.Clouds[0].Place + new Vector2(1.2f, 0f);
            }

            Enemy clod = visit.Enemies.Add("clod", start);
            visit.Wait(70);
            Assert.Equal(clod.Fighter.MostHealth, clod.Fighter.Health);
            return Vector2.Distance(start, clod.Fighter.Feet);
        }
    }

    [Fact]
    public void ThickHoneyStaysLonger()
    {
        Assert.True(Count(2) > Count(0) * 1.9f);

        static int Count(int thick)
        {
            RoomVisit visit = Begin("honey", ("thick-honey", thick));
            Throw(visit);
            visit.WaitUntil(() => visit.Fight.Clouds.Length > 0);
            return visit.WaitUntil(() => visit.Fight.Clouds.Length == 0, 2000);
        }
    }

    [Fact]
    public void ThunderThrowsBackEverybodyAround()
    {
        RoomVisit visit = Begin("thunder");
        Enemy[] enemies = [.. new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY * 1.2f }.Select(way => visit.Enemies.Add("toad", Place + (way * 1.5f)))];
        Throw(visit);
        Assert.All(enemies, enemy => Assert.True(enemy.Fighter.Health < enemy.Fighter.MostHealth));
        Assert.All(enemies, enemy => Assert.True(Vector2.Distance(enemy.Fighter.Feet, Place) > 1.7f));
    }

    [Fact]
    public void RollingThunderReachesFarther()
    {
        Assert.False(Hits(0));
        Assert.True(Hits(2));

        static bool Hits(int count)
        {
            RoomVisit visit = Begin("thunder", ("rolling-thunder", count));
            Enemy boar = visit.Enemies.Add("boar", Place + new Vector2(ThunderReach + 0.9f, 0f));
            visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
            visit.Wait(12);
            return boar.Fighter.Health < boar.Fighter.MostHealth;
        }
    }

    [Fact]
    public void JarsAreFullAgainAfterAWonRoom()
    {
        using var data = TestRoom.OpenGame();
        var tunnels = TestRoom.LoadTunnels(data);
        RoomVisit visit = TestRoom.BeginIn(tunnels, UpgradeMathTests.Load(), tunnels.Rooms.First(room => room.Name == "small-cellar"));
        int jars = visit.JarsLeft;
        visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        AutomaticPlayer player = new();
        Assert.Equal(jars - 1, visit.JarsLeft);

        for (int step = 0; step < 18000 && !visit.IsWon; step++)
        {
            visit.Heroine.Heal(5);
            visit.Step(player.Decide(visit));
        }

        Assert.True(visit.IsWon);
        visit.Wait(2);
        Assert.Equal(jars, visit.JarsLeft);
    }

    private static void Throw(RoomVisit visit)
    {
        visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        visit.WaitUntil(() => visit.Heroine.Move is null);
    }

    private static RoomVisit Begin(string jar, params (string Name, int Count)[] upgrades)
    {
        RoomVisit visit = UpgradeMathTests.Begin([.. upgrades.Where(upgrade => upgrade.Count > 0)]);

        while (visit.Jar.Name != jar)
        {
            visit.Step(new RoomWish(default, IsChangingJar: true));
        }

        return visit;
    }
}
