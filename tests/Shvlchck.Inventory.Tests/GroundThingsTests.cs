// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Inventory.Tests;

/// <summary>Things on the ground, which somebody takes by walking over them.</summary>
public sealed class GroundThingsTests
{
    private const int Bag = 0;

    private readonly ThingGrids grids = new(
        new Dictionary<string, ThingRule> { ["hat"] = new("hat", 1, 0), ["coin"] = new("money", 5, 1) }, [ThingGridRule.CreateOpen("bag", 2)]);

    private readonly GroundThings ground;

    public GroundThingsTests()
    {
        ground = new GroundThings(grids, Bag, reach: 1f);
    }

    [Fact]
    public void OnlyWhatIsNearIsTaken()
    {
        ground.Lay(new ThingStack("hat"), new Vector2(3f, 0f));
        ground.Step(Vector2.Zero);
        Assert.Empty(ground.Taken);
        ground.Step(new Vector2(2.1f, 0f));
        Assert.Equal([new ThingStack("hat")], ground.Taken);
        Assert.Empty(ground.All);
        Assert.Equal(1, grids.Count(Bag, "hat"));
    }

    [Fact]
    public void WhatDoesNotFitStays()
    {
        grids.Add(Bag, new ThingStack("hat"));
        ground.Lay(new ThingStack("coin", 7), Vector2.Zero);
        ground.Step(Vector2.Zero);
        Assert.Equal((5, 2, true), (grids.Count(Bag, "coin"), Assert.Single(ground.All).Stack.Count, ground.WasRefused));
        Assert.True(ground.All[0].IsRefused);

        // It says so once, and takes the rest as soon as there is room.
        ground.Step(Vector2.Zero);
        Assert.False(ground.WasRefused);
        grids.Remove(Bag, "hat", 1);
        ground.Step(Vector2.Zero);
        Assert.Equal(7, grids.Count(Bag, "coin"));
        Assert.Empty(ground.All);
    }

    [Fact]
    public void WhatWasPutDownStaysUntilSomebodyComesBack()
    {
        ground.Lay(new ThingStack("hat"), Vector2.Zero, isPutDown: true);
        ground.Step(Vector2.Zero);
        Assert.True(Assert.Single(ground.All).WaitsUntilSomebodyLeaves);
        ground.Step(new Vector2(2f, 0f));
        ground.Step(Vector2.Zero);
        Assert.Empty(ground.All);
    }

    [Fact]
    public void TheSameThingsInOnePlaceAreOneStack()
    {
        ground.Lay(new ThingStack("coin", 2), Vector2.Zero);
        ground.Lay(new ThingStack("coin", 3), new Vector2(0.4f, 0f));
        ground.Lay(new ThingStack("coin", 1, "old"), Vector2.Zero);
        Assert.Equal([5, 1], ground.All.Select(thing => thing.Stack.Count));
    }

    [Fact]
    public void WalkingOverThingsMakesNoGarbage()
    {
        grids.Add(Bag, new ThingStack("hat"));
        ground.Lay(new ThingStack("coin", 90), Vector2.Zero);
        GarbageCheck.AssertMakesNone(() => ground.Step(Vector2.Zero));
    }
}
