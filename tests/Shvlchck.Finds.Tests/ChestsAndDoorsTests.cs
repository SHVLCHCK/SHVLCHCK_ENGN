// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;

namespace Shvlchck.Finds.Tests;

/// <summary>Opening chests and doors on a map.</summary>
public sealed class ChestsAndDoorsTests
{
    [Fact]
    public void ClosedDoorsAndChestsAreSolid()
    {
        TileMap map = TestFinds.CreateRoom();
        ChestsAndDoors all = new(TestFinds.CreateCarried(), map);

        Assert.Equal(["key-chest", "cake-chest", "gate", "small-door"], all.All.Select(one => one.Name));
        Assert.All(all.All, one => Assert.Equal(TileShape.Solid, map.GetShape(one.Tiles[0].Column, one.Tiles[0].Row)));
    }

    [Fact]
    public void AChestNeedsItsFactsAndGivesWhatItHoldsOnce()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        ChestsAndDoors all = new(carried, TestFinds.CreateRoom());

        Opening locked = all.Open("key-chest");
        Assert.Equal((OpeningOutcome.Locked, "asked"), (locked.Outcome, locked.MissingFact));

        carried.Memory.AddFact("asked");
        Opening opened = all.Open("key-chest");

        Assert.Equal(OpeningOutcome.Opened, opened.Outcome);
        Assert.Equal("gate-key", Assert.Single(opened.Things).Name);
        Assert.Equal(OpeningOutcome.AlreadyOpen, all.Open("key-chest").Outcome);
        Assert.True(carried.Memory.HasFact("opened-key-chest"));
    }

    [Fact]
    public void AChestSetsItsFacts()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        ChestsAndDoors all = new(carried, TestFinds.CreateRoom());

        all.Open("cake-chest");

        Assert.True(carried.Memory.HasFact("opened-the-pantry"));
        Assert.Equal(2, carried.Count("cake"));
    }

    [Fact]
    public void ADoorNeedsItsThingAndAKeyThatIsKeptStays()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        TileMap map = TestFinds.CreateRoom();
        ChestsAndDoors all = new(carried, map);
        ChestOrDoor gate = all.All.Single(one => one.Name == "gate");

        Assert.Equal("gate-key", all.Open("gate").MissingThing);
        carried.Give("gate-key");

        Assert.Equal(OpeningOutcome.Opened, all.Open("gate").Outcome);
        Assert.Equal(TileShape.Empty, map.GetShape(gate.Tiles[0].Column, gate.Tiles[0].Row));
        Assert.True(carried.Has("gate-key"));
    }

    [Fact]
    public void AKeyThatIsUsedUpIsGone()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        carried.Give("small-key");
        ChestsAndDoors all = new(carried, TestFinds.CreateRoom());

        Opening opening = all.Open("small-door");

        Assert.Equal(("small-key", -1), (opening.Things[0].Name, opening.Things[0].Count));
        Assert.False(carried.Has("small-key"));
    }

    [Fact]
    public void WhatIsNearIsTheClosestOneAndAnOpenDoorIsNot()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        carried.Give("gate-key");
        ChestsAndDoors all = new(carried, TestFinds.CreateRoom());
        Vector2 besideGate = new(5.5f, 3f);

        Assert.Equal("gate", all.FindNear(besideGate, 0.6f)!.Name);
        all.Open("gate");

        Assert.Equal("key-chest", all.FindNear(new Vector2(5.2f, 3.5f), 0.6f)!.Name);
        Assert.Null(all.FindNear(besideGate, 0.3f));
    }

    [Fact]
    public void WhatWasOpenIsOpenAfterLoading()
    {
        GameMemory memory = new();
        CarriedThings carried = TestFinds.CreateCarried(memory);
        carried.Give("gate-key");
        new ChestsAndDoors(carried, TestFinds.CreateRoom()).Open("gate");

        TileMap map = TestFinds.CreateRoom();
        ChestsAndDoors again = new(TestFinds.CreateCarried(memory), map);
        ChestOrDoor gate = again.All.Single(one => one.Name == "gate");

        Assert.True(again.IsOpen("gate"));
        Assert.Equal(TileShape.Empty, map.GetShape(gate.Tiles[0].Column, gate.Tiles[0].Row));
    }

    [Fact]
    public void AnUnknownNameIsAMistake()
    {
        ChestsAndDoors all = new(TestFinds.CreateCarried(), TestFinds.CreateRoom());

        Assert.Throws<ArgumentException>(() => all.Open("window"));
    }

    [Fact]
    public void LookingForWhatIsNearMakesNoGarbage()
    {
        ChestsAndDoors all = new(TestFinds.CreateCarried(), TestFinds.CreateRoom());
        all.FindNear(new Vector2(2f, 2f), 0.6f);

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 100; step++)
        {
            all.FindNear(new Vector2(2f, 2f), 0.6f);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
