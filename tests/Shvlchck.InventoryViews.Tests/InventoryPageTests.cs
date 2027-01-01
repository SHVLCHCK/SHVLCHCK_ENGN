// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Inventory;
using static Shvlchck.InventoryViews.Tests.PageExample;
using Shvlchck.Tests.Shared;

namespace Shvlchck.InventoryViews.Tests;

/// <summary>A page with grids, used with keys and with the mouse, without a window.</summary>
public sealed class InventoryPageTests
{
    [Fact]
    public void KeysCarryAThingFromTheBagIntoTheChest()
    {
        PageExample example = new();
        example.Go(right: 1, up: 0);
        Assert.Equal(new SquarePlace(Bag, 0), example.Page.Chosen);
        example.PressChoose();
        Assert.Equal(new SquarePlace(Bag, 0), example.Page.Carried);

        for (int press = 0; press < 3; press++)
        {
            example.Go(right: 1, up: 0);
        }

        Assert.Equal((new SquarePlace(Chest, 0), true), (example.Page.Goal!.Value, example.Page.IsGoalAccepted));
        example.PressChoose();
        Assert.Equal((5, InventoryDeed.Moved), (example.Grids.Count(Chest, "apple"), example.Page.Deed));
    }

    /// <summary>A narrow window shows the other layout, and the mouse finds the same squares and buttons there.</summary>
    [Theory]
    [InlineData(1600, 900)]
    [InlineData(400, 800)]
    public void TheMouseCanDoEverything(int width, int height)
    {
        PageExample example = new() { Screen = new ScreenSize(width, height) };
        SquarePlace apples = new(Bag, 0);
        Assert.All(example.Page.Places, place => Assert.Equal(place, example.Page.FindPlace(example.Page.GetCenter(place, example.Screen), example.Screen)));

        example.Click(apples);
        example.Click(new SquarePlace(Chest, 3));
        Assert.Equal(5, example.Grids[new(Chest, 3)].Count);

        example.Click(new SquarePlace(Chest, 3));
        example.Click(InventoryCommand.Send);
        Assert.Equal(5, example.Grids[apples].Count);

        example.Click(apples);
        example.Click(InventoryCommand.Halve);
        Assert.Equal((3, 2), (example.Grids[apples].Count, example.Grids[new(Bag, 2)].Count));
        example.Click(InventoryCommand.Sort);
        Assert.Equal(5, example.Grids[apples].Count);

        example.Click(apples);
        example.Click(InventoryCommand.Use);
        Assert.Equal((4, InventoryDeed.None, "It was sweet."), (example.Grids[apples].Count, example.Page.Deed, example.Page.Message));

        example.Click(apples);
        example.Click(InventoryCommand.PutDown);
        Assert.Equal([new ThingStack("apple", 4)], example.Ground);
        Assert.True(example.Click(InventoryCommand.Close));
    }

    [Fact]
    public void TheOtherMouseButtonUsesWhatIsBelowIt()
    {
        PageExample example = new();
        example.Page.Step(new InventoryInput(
            new DragInput { ScreenSize = example.Screen, MousePosition = example.Page.GetCenter(new SquarePlace(Bag, 1), example.Screen) }, IsUsingAtMouse: true));
        Assert.Equal("cap", example.Grids[new(Worn, 0)].Thing);
    }

    [Fact]
    public void AGridThatIsNotOpenIsLeftOutAndSaysWhy()
    {
        PageExample example = new(isChestHere: false);
        Assert.Equal((false, 7), (example.Page.IsOpen(Chest), example.Page.Places.Count));
        example.Go(right: 1, up: 0);
        example.Press(InventoryCommand.Send);
        Assert.Equal((InventoryDeed.Refused, "The chest is at home."), (example.Page.Deed, example.Page.Message));
        Assert.Equal(5, example.Grids.Count(Bag, "apple"));
    }

    [Fact]
    public void WhatIsNotPossibleSaysWhy()
    {
        PageExample example = new();
        example.Click(new SquarePlace(Bag, 0));
        example.Click(new SquarePlace(Worn, 0));
        Assert.Equal("It does not fit.", example.Page.Message);
        example.Page.Step(new InventoryInput(new DragInput { ScreenSize = example.Screen, IsBackPressed = true }));

        example.Click(new SquarePlace(Bag, 4));
        example.Press(InventoryCommand.Halve);
        Assert.Equal((InventoryDeed.Refused, "Nothing there."), (example.Page.Deed, example.Page.Message));
    }

    [Fact]
    public void AStepInWhichNothingChangesMakesNoGarbage()
    {
        PageExample example = new();
        InventoryInput rest = new(new DragInput { ScreenSize = example.Screen, MousePosition = example.Page.GetCenter(new SquarePlace(Bag, 0), example.Screen) });
        GarbageCheck.AssertMakesNone(() => example.Page.Step(rest));
    }
}
