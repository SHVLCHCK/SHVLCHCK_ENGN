// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>The holes that she digs, and the wall that breaks.</summary>
public sealed class DiggingTests
{
    private const string InHole = "in-hole";

    [Fact]
    public void AHoleHoldsWhoeverRunsIntoItAndThenLetsGo()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        DigToTheRight(visit);
        Enemy clod = visit.Enemies.Add("clod", visit.Feet + new Vector2(4f, 0f));

        visit.WaitUntil(() => clod.Fighter.Move == InHole);
        Vector2 held = clod.Fighter.Feet;
        int steps = visit.WaitUntil(() => clod.Fighter.Move != InHole);

        Assert.InRange(steps, 1.8f * TestRoom.StepsPerSecond, 2.4f * TestRoom.StepsPerSecond);
        Assert.True(Vector2.Distance(held, clod.Fighter.Feet) < 0.2f);
        Assert.Equal(0, visit.Holes.All.Length);
        Assert.Equal(visit.Heroine.MostHealth, visit.Heroine.Health);
    }

    [Fact]
    public void AFourthHoleClosesTheOldest()
    {
        RoomVisit visit = TestRoom.BeginAlone();

        for (int hole = 0; hole < 4; hole++)
        {
            visit.Step(new RoomWish(Vector2.UnitX, IsDigging: true));
            visit.WaitUntil(() => visit.Heroine.Move is null);

            for (int step = 0; step < 20; step++)
            {
                visit.Step(new RoomWish(hole % 2 == 0 ? Vector2.UnitX : Vector2.UnitY));
            }
        }

        Assert.Equal([2, 3, 4], visit.Holes.All.ToArray().Select(hole => hole.Number));
    }

    [Fact]
    public void AnEmptyHoleClosesAfterTwelveSeconds()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        DigToTheRight(visit);

        visit.Wait(11 * TestRoom.StepsPerSecond);
        Assert.Equal(1, visit.Holes.All.Length);

        visit.Wait(2 * TestRoom.StepsPerSecond);
        Assert.Equal(0, visit.Holes.All.Length);
    }

    [Fact]
    public void AHoleNeedsRoom()
    {
        RoomVisit visit = TestRoom.BeginAlone();

        for (int step = 0; step < 120; step++)
        {
            visit.Step(new RoomWish(-Vector2.UnitY));
        }

        visit.Step(new RoomWish(-Vector2.UnitY, IsDigging: true));
        visit.Wait(60);

        Assert.Equal(0, visit.Holes.All.Length);
    }

    [Fact]
    public void SheWalksOverHerOwnHoles()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        DigToTheRight(visit);
        float before = visit.Feet.X;

        for (int step = 0; step < 40; step++)
        {
            visit.Step(new RoomWish(Vector2.UnitX));
        }

        Assert.True(visit.Feet.X - before > 2f);
    }

    /// <summary>Three blows with the shovel, or one with the pickaxe.</summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    public void TheSoftWallBreaksAndOpensTheWay(bool usesPickaxe, int blows)
    {
        RoomVisit visit = TestRoom.BeginAlone();
        GoToTheSoftWall(visit);
        visit.Step(new RoomWish(Vector2.UnitY, IsChangingTool: usesPickaxe));

        for (int blow = 1; blow <= blows; blow++)
        {
            Assert.False(visit.SoftWalls.IsBroken(1));
            visit.Step(new RoomWish(Vector2.UnitY, IsSwinging: true));
            visit.WaitUntil(() => visit.Heroine.Move is null);
        }

        Assert.True(visit.SoftWalls.IsBroken(1), $"She stands at {visit.Feet} and looks to {visit.Heading}.");

        for (int step = 0; step < 60; step++)
        {
            visit.Step(new RoomWish(Vector2.UnitY));
        }

        Assert.True(visit.Feet.Y > 8f, $"She is at {visit.Feet}.");
    }

    [Fact]
    public void AHeartBehindTheSoftWallHealsHer()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        Assert.Equal(2, visit.Enemies.Things.Length);
        visit.Enemies.Add("clod", visit.Feet + new Vector2(1f, 0f));
        visit.WaitUntil(() => visit.Heroine.Health < visit.Heroine.MostHealth);
        int hurt = visit.Heroine.Health;

        visit.Enemies.Drop("heart", visit.Feet);
        visit.Wait(5);

        Assert.Equal(hurt + 1, visit.Heroine.Health);
    }

    private static void DigToTheRight(RoomVisit visit)
    {
        visit.Step(new RoomWish(Vector2.UnitX, IsDigging: true));
        visit.WaitUntil(() => visit.Holes.All.Length == 1, 60);
        visit.WaitUntil(() => visit.Heroine.Move is null, 60);
    }

    /// <summary>The wall is in the columns 12 and 13, and she comes from below.</summary>
    private static void GoToTheSoftWall(RoomVisit visit)
    {
        while (visit.Feet.X < 13f)
        {
            visit.Step(new RoomWish(Vector2.UnitX));
        }

        for (int step = 0; step < 120; step++)
        {
            visit.Step(new RoomWish(Vector2.UnitY));
        }
    }
}
