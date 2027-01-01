// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Upgrades;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

public sealed class NewEnemiesTests
{
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    /// <summary>People need this long to see a warning and to walk away.</summary>
    [Fact]
    public void EveryAttackWarnsLongEnough()
    {
        FightFiles files = UpgradeMathTests.Load();

        foreach ((string name, EnemySettings enemy) in files.Enemies.Enemies)
        {
            foreach (EnemyAttack attack in enemy.Attacks ?? [])
            {
                IReadOnlyList<MovePart> move = files.Moves.GetMove(attack.Move);

                if (move.Any(part => part is StrikePart or DashPart or ShootPart))
                {
                    Assert.True(move.OfType<WarnPart>().Sum(part => part.Seconds) >= 0.4f, $"'{name}' warns too briefly.");
                }
            }
        }
    }

    [Fact]
    public void ABoarThatRunsIntoAWallIsStunned()
    {
        TileMap map = Begin(Place).Map;
        Vector2 wall = Place;

        while (map.IsLineFree(Place, wall + Vector2.UnitX))
        {
            wall += Vector2.UnitX;
        }

        RoomVisit visit = Begin(wall);
        Enemy boar = visit.Enemies.Add("boar", wall - new Vector2(3f, 0f));
        visit.WaitUntil(() => boar.Fighter.Part is WarnPart && !boar.Fighter.IsAiming);
        visit.Step(new RoomWish(-Vector2.UnitY, IsRolling: true));
        visit.WaitUntil(() => boar.Fighter.Move == "stunned", 240);
    }

    /// <summary>What the toad spits stays within the strip that it warned of.</summary>
    [Fact]
    public void SpitStaysInItsWarning()
    {
        RoomVisit visit = Begin(Place + new Vector2(-3f, 0f));
        Enemy toad = visit.Enemies.Add("toad", Place + new Vector2(2f, 0f));
        List<HitArea> areas = [];
        visit.WaitUntil(() =>
        {
            if (toad.Fighter.Part is WarnPart)
            {
                visit.Fight.FindWarnedAreas(toad.Fighter, areas);
            }

            return visit.Fight.Shots.Length > 0;
        });
        HitArea area = Assert.Single(areas);

        while (visit.Fight.Shots.Length > 0)
        {
            Vector2 way = visit.Fight.Shots[0].Place - area.Place;
            Assert.True(MathF.Abs((way.X * area.Direction.Y) - (way.Y * area.Direction.X)) < 0.05f);
            Assert.InRange(Vector2.Dot(way, area.Direction), 0f, area.Tiles + 0.01f);
            visit.Step(default);
        }
    }

    /// <summary>The lantern shines a few times, and then it goes out. So a room with a mole always ends.</summary>
    [Fact]
    public void ALanternMoleCallsOnlyAFewTimes()
    {
        RoomVisit visit = Begin(Place + new Vector2(-2f, 0f));
        Enemy mole = visit.Enemies.Add("lantern-mole", Place + new Vector2(4f, 0f));
        int most = visit.Files.Fight.MostCalls["lantern-mole"];
        int calls = 0;
        int put = 0;

        for (int step = 0; step < 90 * TestRoom.StepsPerSecond; step++)
        {
            int before = visit.Enemies.All.Length;
            visit.Step(default);
            calls += visit.Enemies.All.Length > before ? 1 : 0;

            foreach (Enemy enemy in visit.Enemies.All)
            {
                if (enemy != mole && !enemy.Fighter.IsBeaten)
                {
                    enemy.Fighter.MoveTo(Place + new Vector2(-100f, put++ % 7));
                }
            }
        }

        Assert.InRange(calls, 1, most);
        Assert.False(visit.Calls.CanCall(mole.Fighter));
    }

    [Fact]
    public void BeatenEnemiesAndDiggingLeaveBricks()
    {
        RoomVisit visit = Begin(Place);

        for (int count = 0; count < 60; count++)
        {
            Enemy clod = visit.Enemies.Add("big-clod", Place);
            visit.WaitUntil(() =>
            {
                visit.Heroine.Heal(5);
                visit.Step(new RoomWish(Vector2.Normalize(clod.Fighter.Center - visit.Heroine.Center), IsSwinging: true));
                return clod.Fighter.IsBeaten;
            }, 1200);
        }

        visit.Wait(120);
        Assert.InRange(visit.BrickCount, 10, 200);
    }

    private static RoomVisit Begin(Vector2 start)
    {
        return UpgradeMathTests.BeginAt(start, ("second-breakfast", 3));
    }
}
