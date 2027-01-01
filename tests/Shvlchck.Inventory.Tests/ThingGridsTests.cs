// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Inventory.Tests;

/// <summary>The rules of squares and stacks, with things of their own. They know nothing about the game.</summary>
public sealed class ThingGridsTests
{
    private const int Bag = 0;
    private const int Chest = 1;
    private const int Worn = 2;

    private static readonly Dictionary<string, ThingRule> Things = new()
    {
        ["sword"] = new ThingRule("weapon", 1, 0),
        ["axe"] = new ThingRule("weapon", 1, 1),
        ["cap"] = new ThingRule("hat", 1, 2),
        ["cake"] = new ThingRule("food", 5, 3),
        ["brick"] = new ThingRule("brick", 20, 4),
    };

    private readonly ThingGrids grids = Create();

    [Fact]
    public void AMoveGoesIntoAnEmptySquare()
    {
        Put(Bag, 0, "cake", 3);
        Assert.Equal(MoveAnswer.Done, Move(Bag, 0, Bag, 3));
        Assert.Equal(["bag 3: 3 cake"], Describe());
    }

    [Fact]
    public void TwoDifferentThingsChangePlaces()
    {
        Put(Bag, 0, "cake", 3);
        Put(Chest, 5, "brick", 7);
        Assert.Equal(MoveAnswer.Done, Move(Bag, 0, Chest, 5));
        Assert.Equal(["bag 0: 7 brick", "chest 5: 3 cake"], Describe());
    }

    [Theory]
    [InlineData(1, 3, true, 0, 4)]
    [InlineData(4, 3, true, 2, 5)]
    [InlineData(4, 5, false, 4, 5)]
    public void TheSameThingsArePutTogetherUpToTheirLimit(int moved, int there, bool isMoved, int left, int together)
    {
        Put(Bag, 0, "cake", moved);
        Put(Bag, 1, "cake", there);
        Assert.Equal(isMoved ? MoveAnswer.Done : MoveAnswer.SquareIsFull, Move(Bag, 0, Bag, 1));
        Assert.Equal((left, together), (grids[new(Bag, 0)].Count, grids[new(Bag, 1)].Count));
    }

    [Fact]
    public void VariantsOfAThingAreNotPutTogether()
    {
        grids.Add(Bag, new ThingStack("cake", 2, "sweet"));
        grids.Add(Bag, new ThingStack("cake", 2));
        Assert.Equal(["bag 0: 2 cake sweet", "bag 1: 2 cake"], Describe());
        Assert.Equal(4, grids.Count(Bag, "cake"));
        Assert.Equal(MoveAnswer.Done, Move(Bag, 0, Bag, 1));
        Assert.Equal(["bag 0: 2 cake", "bag 1: 2 cake sweet"], Describe());
    }

    [Fact]
    public void ASquareSaysWhyItRefuses()
    {
        Put(Worn, 0, "sword", 1);
        Put(Bag, 0, "cap", 1);
        Put(Bag, 1, "axe", 1);

        AssertRefused(MoveAnswer.NothingThere, () => Move(Bag, 3, Bag, 4));
        AssertRefused(MoveAnswer.SamePlace, () => Move(Bag, 0, Bag, 0));
        AssertRefused(MoveAnswer.NotAccepted, () => Move(Bag, 0, Worn, 0));
        AssertRefused(MoveAnswer.IsNeeded, () => Move(Worn, 0, Bag, 5));
        AssertRefused(MoveAnswer.CannotChangePlaces, () => Move(Worn, 0, Bag, 0));
        AssertRefused(MoveAnswer.IsNeeded, () => grids.Send(new(Worn, 0), Bag));
        AssertRefused(MoveAnswer.IsNeeded, () => grids.Take(new(Worn, 0), out _));
        AssertRefused(MoveAnswer.NothingThere, () => grids.Take(new(Bag, 5), out _));
        AssertRefused(MoveAnswer.TooFew, () => grids.Halve(new(Bag, 0)));
        AssertRefused(MoveAnswer.TooFew, () => grids.Remove(Bag, "cake", 1));
        AssertRefused(MoveAnswer.CannotBeSorted, () => grids.Sort(Worn));
        AssertRefused(MoveAnswer.NotAccepted, () => grids.Add(Worn, new ThingStack("cake")));
        Assert.Equal(MoveAnswer.Done, Move(Worn, 0, Bag, 1));
    }

    [Fact]
    public void SendingFillsStacksFirstAndThenEmptySquares()
    {
        Put(Chest, 2, "cake", 3);
        Put(Bag, 4, "cake", 4);
        Assert.Equal(MoveAnswer.Done, grids.Send(new(Bag, 4), Chest));
        Assert.Equal(["chest 0: 2 cake", "chest 2: 5 cake"], Describe());
    }

    /// <summary>A new cap goes onto the head, and the one that was there goes where the new one was.</summary>
    [Fact]
    public void SendingToAPlaceForOneKindChangesPlaces()
    {
        Put(Worn, 0, "sword", 1);
        Put(Bag, 4, "axe", 1);
        Assert.Equal(MoveAnswer.Done, grids.Send(new(Bag, 4), Worn));
        Assert.Equal(["bag 4: 1 sword", "worn 0: 1 axe"], Describe());
    }

    [Fact]
    public void SendingIntoAFullGridChangesNothing()
    {
        for (int square = 0; square < 12; square++)
        {
            Put(Bag, square, "sword", 1);
        }

        Put(Chest, 0, "brick", 3);
        AssertRefused(MoveAnswer.NoRoom, () => grids.Send(new(Chest, 0), Bag));
        AssertRefused(MoveAnswer.NoRoom, () => grids.Add(Bag, new ThingStack("brick", 3)));
    }

    [Theory]
    [InlineData(7, 4, 3)]
    [InlineData(2, 1, 1)]
    public void HalvingLeavesTheLargerHalf(int whole, int stays, int goes)
    {
        Put(Bag, 1, "brick", whole);
        Assert.Equal(MoveAnswer.Done, grids.Halve(new(Bag, 1)));
        Assert.Equal((stays, goes), (grids[new(Bag, 1)].Count, grids[new(Bag, 0)].Count));
    }

    [Fact]
    public void SortingPutsEverythingTogetherInOrder()
    {
        Put(Bag, 3, "brick", 15);
        Put(Bag, 5, "cake", 2);
        Put(Bag, 7, "brick", 15);
        Put(Bag, 9, "sword", 1);
        Assert.Equal(MoveAnswer.Done, grids.Sort(Bag));
        Assert.Equal(["bag 0: 1 sword", "bag 1: 2 cake", "bag 2: 20 brick", "bag 3: 10 brick"], Describe());
    }

    [Fact]
    public void PayingEmptiesTheLastSquaresFirst()
    {
        grids.Add(Bag, new ThingStack("brick", 47));
        Assert.Equal(MoveAnswer.Done, grids.Remove(Bag, "brick", 10));
        Assert.Equal(["bag 0: 20 brick", "bag 1: 17 brick"], Describe());
    }

    [Fact]
    public void PayingLeavesOneInASquareThatMustNotBeEmpty()
    {
        ThingGrids pouch = new(Things, [new ThingGridRule("pouch", [new SquareRule(["food"], IsNeeded: true), new SquareRule(["food"])])]);
        pouch.Add(0, new ThingStack("cake", 7));

        Assert.Equal(MoveAnswer.TooFew, pouch.Remove(0, "cake", 8));
        Assert.Equal(MoveAnswer.IsNeeded, pouch.Remove(0, "cake", 7));
        Assert.Equal(7, pouch.Count(0, "cake"));
        Assert.Equal(MoveAnswer.Done, pouch.Remove(0, "cake", 6));
        Assert.Equal((1, 0), (pouch[new(0, 0)].Count, pouch[new(0, 1)].Count));
        Assert.Equal(MoveAnswer.IsNeeded, pouch.Remove(0, "cake", 1));
    }

    /// <summary>Two of the same cannot change places, so without room for all of them none of them goes.</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void SendingToAPlaceForOneKindNeverSendsAPart(int there)
    {
        ThingGrids meal = new(Things, [ThingGridRule.CreateOpen("bag", 1), new ThingGridRule("plate", [new SquareRule(["food"])])]);
        meal.Add(0, new ThingStack("cake", 3));
        meal.Add(1, new ThingStack("cake", there));

        Assert.Equal(MoveAnswer.NoRoom, meal.Send(new(0, 0), 1));
        Assert.Equal((3, there), (meal.Count(0, "cake"), meal.Count(1, "cake")));
    }

    /// <summary>Nobody puts something on by loading a game, also when the place for it is free. The caller gets it back.</summary>
    [Fact]
    public void LoadingPutsNothingIntoAPlaceForOneKindInAnotherGrid()
    {
        ThingGrids head = new(Things, [new ThingGridRule("worn", [new SquareRule(["hat"])])]);
        PlacedThing saved = new("cellar", 0, new ThingStack("cap"));

        Assert.Equal([saved], head.Restore([saved]));
        Assert.Empty(head.List());
    }

    /// <summary>In a later version, the bag can be smaller, a thing can be gone and a square can be full with fewer.</summary>
    [Fact]
    public void WhatNoLongerFitsGoesSomewhereElseAndIsNeverLostSilently()
    {
        IReadOnlyList<PlacedThing> left = grids.Restore(
        [
            new PlacedThing("bag", 0, new ThingStack("cake", 9)),
            new PlacedThing("bag", 99, new ThingStack("cap")),
            new PlacedThing("bag", 1, new ThingStack("dragon")),
            new PlacedThing("cellar", 0, new ThingStack("brick", 3)),
            new PlacedThing("worn", 0, new ThingStack("cap")),
        ]);

        Assert.Equal(["dragon"], left.Select(placed => placed.Stack.Thing));
        Assert.Equal((9, 3), (grids.Count(Bag, "cake") + grids.Count(Chest, "cake"), grids.Count(Bag, "brick") + grids.Count(Chest, "brick")));
        Assert.Equal(2, grids.Count(Bag, "cap") + grids.Count(Chest, "cap") + grids.Count(Worn, "cap"));
        Assert.True(grids[new(Worn, 0)].IsEmpty);
    }

    [Fact]
    public void AGridNeedsANameOfItsOwn()
    {
        Assert.Throws<ArgumentException>(() => new ThingGrids(Things, [ThingGridRule.CreateOpen("bag", 2), ThingGridRule.CreateOpen("bag", 3)]));
    }

    /// <summary>Whatever a player does in whatever order: nothing is lost or doubled, and everything lies where it may.</summary>
    [Fact]
    public void AfterManyRandomMovesNothingIsLostOrDoubledOrInTheWrongPlace()
    {
        const int Moves = 100_000;
        RandomNumbers random = new(26);
        grids.Add(Worn, new ThingStack("sword"));
        grids.Add(Bag, new ThingStack("axe"));
        grids.Add(Bag, new ThingStack("cap"));
        grids.Add(Bag, new ThingStack("cake", 13));
        grids.Add(Bag, new ThingStack("cake", 4, "sweet"));
        grids.Add(Chest, new ThingStack("brick", 230));
        Dictionary<(string, string?), int> expected = CountAll();
        Dictionary<MoveAnswer, int> answers = [];

        for (int move = 0; move < Moves; move++)
        {
            string[] before = move % 10 == 0 ? Describe() : [];
            int changes = grids.ChangeCount;
            MoveAnswer answer = DoAnything(random);
            answers[answer] = answers.GetValueOrDefault(answer) + 1;

            if (answer != MoveAnswer.Done)
            {
                Assert.Equal(changes, grids.ChangeCount);
                Assert.True(move % 10 != 0 || before.SequenceEqual(Describe()), $"The refused move {move} ({answer}) changed something.");
            }

            AssertIsRight(move);

            if (move % 100 == 0)
            {
                Assert.Equal(expected, CountAll());
                ThingGrids loaded = Create();
                Assert.Empty(loaded.Restore(grids.List()));
                Assert.Equal(grids.List(), loaded.List());
            }
        }

        // Every answer came up, or the test would not have tried it.
        Assert.Equal(Enum.GetValues<MoveAnswer>().Where(answer => answer != MoveAnswer.NotAllowed).Order(), answers.Keys.Order());
    }

    [Fact]
    public void MovingThingsMakesNoGarbage()
    {
        grids.Add(Bag, new ThingStack("cake", 4));
        ThingStack brick = new("brick", 3);
        GarbageCheck.AssertMakesNone(() =>
        {
            grids.Add(Bag, brick);
            grids.Remove(Bag, "brick", 3);
            grids.Move(new(Bag, 0), new(Bag, 5));
            grids.Send(new(Bag, 5), Chest);
            grids.Send(grids.Find(Chest, "cake")!.Value, Bag);
        });
    }

    private MoveAnswer DoAnything(RandomNumbers random)
    {
        SquarePlace from = Pick(random);

        // Taking something out and putting it back is what a player does with the ground.
        switch (random.NextInteger(0, 10))
        {
            case < 5:
                return grids.Move(from, Pick(random));
            case 5 or 6:
                return grids.Send(from, random.NextInteger(0, 2));
            case 7:
                return grids.Halve(from);
            case 8:
                return random.NextInteger(0, 9) == 0 ? grids.Sort(random.NextInteger(0, 2)) : grids.Remove(from.Grid, "cap", 2);
            case 9:
                return PayWithWhatIsWorn(random.NextInteger(0, 1));
            default:
                MoveAnswer taken = grids.Take(from, out ThingStack stack);
                return taken == MoveAnswer.Done ? grids.Add(from.Grid, stack) : taken;
        }
    }

    /// <summary>What is in the hands cannot be paid with. The hat comes back at once, so nothing is missing in the end.</summary>
    private MoveAnswer PayWithWhatIsWorn(int square)
    {
        ThingStack worn = grids[new(Worn, square)];

        if (worn.IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        MoveAnswer paid = grids.Remove(Worn, worn.Thing, 1);
        Assert.Equal(grids.Grids[Worn].Squares[square].IsNeeded ? MoveAnswer.IsNeeded : MoveAnswer.Done, paid);
        return paid == MoveAnswer.Done ? grids.Add(Worn, worn) : paid;
    }

    private SquarePlace Pick(RandomNumbers random)
    {
        int grid = random.NextInteger(0, 2);
        return new SquarePlace(grid, random.NextInteger(0, grids.Grids[grid].Squares.Count - 1));
    }

    private void AssertIsRight(int move)
    {
        for (int grid = 0; grid < grids.Grids.Count; grid++)
        {
            ReadOnlySpan<ThingStack> squares = grids.GetSquares(grid);

            for (int square = 0; square < squares.Length; square++)
            {
                SquareRule rule = grids.Grids[grid].Squares[square];
                ThingStack stack = squares[square];
                bool isRight = stack.IsEmpty
                    ? !rule.IsNeeded
                    : stack.Count <= Things[stack.Thing].MostInSquare && rule.Accepts?.Contains(Things[stack.Thing].Kind) != false;

                if (!isRight)
                {
                    Assert.Fail($"After move {move}, square {square} of grid {grid} must not hold {stack}.");
                }
            }
        }
    }

    private Dictionary<(string, string?), int> CountAll()
    {
        return grids.List().GroupBy(placed => (placed.Stack.Thing, placed.Stack.Variant)).OrderBy(group => group.Key)
            .ToDictionary(group => group.Key, group => group.Sum(placed => placed.Stack.Count));
    }

    private void AssertRefused(MoveAnswer expected, Func<MoveAnswer> move)
    {
        (string[] before, int changes) = (Describe(), grids.ChangeCount);
        Assert.Equal(expected, move());
        Assert.Equal(changes, grids.ChangeCount);
        Assert.Equal(before, Describe());
    }

    private MoveAnswer Move(int fromGrid, int fromSquare, int toGrid, int toSquare)
    {
        return grids.Move(new SquarePlace(fromGrid, fromSquare), new SquarePlace(toGrid, toSquare));
    }

    /// <summary>Puts something into one square, whatever is in the others.</summary>
    private void Put(int grid, int square, string thing, int count)
    {
        grids.Restore([.. grids.List(), new PlacedThing(grids.Grids[grid].Name, square, new ThingStack(thing, count))]);
    }

    private string[] Describe()
    {
        return [.. grids.List().Select(placed => $"{placed.Grid} {placed.Square}: {placed.Stack.Count} {placed.Stack.Thing} {placed.Stack.Variant}".TrimEnd())];
    }

    private static ThingGrids Create()
    {
        return new ThingGrids(
            Things,
            [
                ThingGridRule.CreateOpen("bag", 12),
                ThingGridRule.CreateOpen("chest", 40),
                new ThingGridRule("worn", [new SquareRule(["weapon"], IsNeeded: true), new SquareRule(["hat"])]),
            ]);
    }
}
