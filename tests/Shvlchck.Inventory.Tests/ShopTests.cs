// 270101_code
// 261231_documentation
namespace Shvlchck.Inventory.Tests;

/// <summary>A game can refuse a move from one grid to another, such as when somebody cannot pay in a shop.</summary>
public sealed class ShopTests
{
    private const int Bag = 0;
    private const int Shop = 1;

    private readonly ThingGrids grids = new(
        new Dictionary<string, ThingRule> { ["lamp"] = new("tool", 1, 0), ["apple"] = new("food", 10, 1) },
        [ThingGridRule.CreateOpen("bag", 4), ThingGridRule.CreateOpen("shop", 4)]);

    private int coins = 5;

    public ShopTests()
    {
        grids.Add(Shop, new ThingStack("lamp"));
        grids.Add(Shop, new ThingStack("apple", 6));
        grids.Allows = move => move.From != Shop || FindPrice(move.Stack) <= coins;
    }

    [Fact]
    public void WhatCostsTooMuchStaysInTheShop()
    {
        int before = grids.ChangeCount;
        Assert.Equal(MoveAnswer.NotAllowed, grids.CheckMove(new(Shop, 0), new(Bag, 0)));
        Assert.Equal(MoveAnswer.NotAllowed, grids.Move(new(Shop, 0), new(Bag, 0)));
        Assert.Equal(MoveAnswer.NotAllowed, grids.Send(new(Shop, 1), Bag));
        Assert.Equal(before, grids.ChangeCount);

        coins = 8;
        Assert.Equal(MoveAnswer.Done, grids.Send(new(Shop, 0), Bag));
        Assert.Equal(1, grids.Count(Bag, "lamp"));
    }

    /// <summary>Only the four that still fit into the square of the bag have to be paid.</summary>
    [Fact]
    public void OnlyWhatReallyMovesIsAsked()
    {
        grids.Add(Bag, new ThingStack("apple", 6));
        Assert.Equal(MoveAnswer.Done, grids.Move(new(Shop, 1), new(Bag, 0)));
        Assert.Equal((10, 2), (grids.Count(Bag, "apple"), grids.Count(Shop, "apple")));
    }

    /// <summary>When two things change places, the game is asked about both.</summary>
    [Fact]
    public void AnExchangeNeedsBothAnswers()
    {
        grids.Add(Bag, new ThingStack("apple"));
        Assert.Equal(MoveAnswer.NotAllowed, grids.Move(new(Bag, 0), new(Shop, 0)));
        coins = 100;
        Assert.Equal(MoveAnswer.Done, grids.Move(new(Bag, 0), new(Shop, 0)));
        Assert.Equal((1, 1), (grids.Count(Bag, "lamp"), grids.Count(Bag, "apple") + 1));
    }

    [Fact]
    public void InsideOneGridNobodyIsAsked()
    {
        coins = 0;
        Assert.Equal(MoveAnswer.Done, grids.Move(new(Shop, 0), new(Shop, 3)));
        Assert.Equal(MoveAnswer.Done, grids.Sort(Shop));
    }

    private static int FindPrice(ThingStack stack)
    {
        return stack.Thing == "lamp" ? 8 : stack.Count;
    }
}
