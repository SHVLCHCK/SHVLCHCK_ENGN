// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Traps.Tests;

public sealed class DugHolesTests
{
    private static readonly Vector2 Place = new(2.5f, 2.3f);

    [Fact]
    public void AHoleIsInFrontOfWhoeverDigsIt()
    {
        TestTraps test = Create();

        DugHole? hole = test.Holes.Dig(test.Digger);

        Assert.NotNull(hole);
        Assert.Equal(test.Digger.Middle + Vector2.UnitX, hole.Place);
        Assert.Equal(1, test.Holes.All.Length);
    }

    [Fact]
    public void WhoeverIsHeldBeginsTheMoveAndTheHoleClosesAfterIt()
    {
        TestTraps test = Create();
        DugHole hole = test.Holes.Dig(test.Digger)!;
        Enemy rat = test.Enemies.Add("rat", hole.Place);

        test.Step(0.5f);
        Assert.Equal((TestTraps.Trapped, 1), (rat.Fighter.Move, hole.HeldCount));

        test.Step(0.7f);
        Assert.Null(rat.Fighter.Move);
        Assert.Equal(0, test.Holes.All.Length);
    }

    [Fact]
    public void AFullHoleAndSomebodyWithoutTheMoveAreNoTrap()
    {
        TestTraps test = Create();
        DugHole hole = test.Holes.Dig(test.Digger)!;
        Enemy bird = test.Enemies.Add("bird", hole.Place);
        test.Step(0.1f);
        Assert.Equal((null, 0), (bird.Fighter.Move, hole.HeldCount));

        test.Enemies.Add("rat", hole.Place);
        Enemy second = test.Enemies.Add("rat", hole.Place);
        test.Step(0.1f);

        Assert.Equal((null, 1), (second.Fighter.Move, hole.HeldCount));
    }

    [Fact]
    public void AnEmptyHoleClosesAfterItsTime()
    {
        TestTraps test = Create();
        test.Holes.Dig(test.Digger);

        test.Step(1.9f);
        Assert.Equal(1, test.Holes.All.Length);

        test.Step(0.2f);
        Assert.Equal(0, test.Holes.All.Length);
    }

    [Fact]
    public void OneMoreThanTheMostClosesTheOldest()
    {
        TestTraps test = Create();

        foreach (Vector2 way in new[] { Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX })
        {
            test.Digger.TurnTo(way);
            test.Holes.Dig(test.Digger);
        }

        Assert.Equal([2, 3], test.Holes.All.ToArray().Select(hole => hole.Number));
    }

    [Fact]
    public void AHoleInTheSamePlaceTakesThePlaceOfTheOldOne()
    {
        TestTraps test = Create();
        test.Holes.Dig(test.Digger);

        test.Holes.Dig(test.Digger);

        Assert.Equal(2, Assert.Single(test.Holes.All.ToArray()).Number);
    }

    [Fact]
    public void AtAWallThereIsNoRoom()
    {
        TestTraps test = Create(new Vector2(2.5f, 1.3f));
        test.Digger.TurnTo(-Vector2.UnitY);

        Assert.Null(test.Holes.Dig(test.Digger));
    }

    [Fact]
    public void HolesOutsideOfTwoWallsAreClosed()
    {
        TestTraps test = Create();
        test.Holes.Dig(test.Digger);

        test.Holes.CloseOutside(left: 1f, right: 7f);
        Assert.Equal(1, test.Holes.All.Length);

        test.Holes.CloseOutside(left: 3.2f, right: 7f);
        Assert.Equal(0, test.Holes.All.Length);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        TestTraps test = Create();
        DugHole hole = test.Holes.Dig(test.Digger)!;
        test.Enemies.Add("rat", hole.Place);
        test.Step(0.1f);

        GarbageCheck.AssertMakesNone(() => test.Holes.Step(test.Enemies.All));
    }

    private static TestTraps Create(Vector2? digger = null)
    {
        TileMap map = MapDrawing.Read(
            "########",
            "#......#",
            "#......#",
            "#......#",
            "#......#",
            "########");
        map.IsSolidAboveAndBelow = true;
        return new TestTraps(map, digger ?? Place);
    }
}
