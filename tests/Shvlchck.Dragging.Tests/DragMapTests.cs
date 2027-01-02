// 270102_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Dragging.Tests;

/// <summary>Goes with keys through a bag of 3 by 4 squares and a chest of 8 by 5 squares to its right, whose rows are not at the same height.</summary>
public sealed class DragMapTests
{
    private const int BagSquares = 12;
    private const int AllSquares = BagSquares + 40;
    private static readonly ScreenSize Screen = new(1280, 720);
    private static readonly DragInput Right = new() { ScreenSize = Screen, StepsRight = 1 };
    private static readonly DragInput Left = new() { ScreenSize = Screen, StepsRight = -1 };
    private static readonly DragInput Up = new() { ScreenSize = Screen, StepsUp = 1 };
    private static readonly DragInput Down = new() { ScreenSize = Screen, StepsUp = -1 };
    private static readonly DragInput Choose = new() { ScreenSize = Screen, IsChoosePressed = true };

    private readonly TwoGrids grids = new();
    private readonly DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.03f });

    [Fact]
    public void KeysGoThroughAGridInFourDirections()
    {
        grids.Fill(Enumerable.Range(0, AllSquares));
        Step(Right);
        Assert.Equal(0, drag.Pointed);
        Assert.Equal([1, 4, 3, 0], new[] { Right, Down, Left, Up }.Select(Point));
    }

    /// <summary>A game that turned a page puts the keys onto it, and the next key goes on from there.</summary>
    [Fact]
    public void TheGameCanPutTheKeysSomewhere()
    {
        grids.Fill(Enumerable.Range(0, AllSquares));
        Step(Right);
        drag.PointAt(BagSquares + 9);
        Step(new DragInput { ScreenSize = Screen });
        Assert.Equal((BagSquares + 9, BagSquares + 9), (drag.KeyPlace, drag.Pointed));
        Assert.Equal(BagSquares + 10, Point(Right));

        Step(Choose);
        drag.PointAt(0);
        Assert.Equal(BagSquares + 10, drag.Carried);
    }

    [Fact]
    public void AtTheEdgeOfEverythingAKeyStays()
    {
        grids.Fill(Enumerable.Range(0, AllSquares));
        Step(Right);
        Assert.Equal((0, 0), (Point(Left), Point(Up)));
    }

    [Fact]
    public void AKeyGoesFromOneGridIntoTheOtherAndBack()
    {
        grids.Fill(Enumerable.Range(0, AllSquares));
        Step(Right);
        Assert.Equal([1, 2, BagSquares, 2], new[] { Right, Right, Right, Left }.Select(Point));
    }

    /// <summary>The keys go through empty squares too, so somebody without a mouse gets to everything, whatever lies where.</summary>
    [Fact]
    public void EverySquareCanBeReached()
    {
        HashSet<int> reached = [];
        Queue<DragInput[]> open = new([[]]);

        while (open.TryDequeue(out DragInput[]? keys))
        {
            DragAndDrop<int, int> fresh = new(new DragSettings { ClickDistance = 0.03f });

            foreach (DragInput key in keys.Prepend(Right))
            {
                fresh.Step(key, grids);
            }

            if (reached.Add(fresh.KeyPlace!.Value))
            {
                Array.ForEach([Right, Left, Up, Down], key => open.Enqueue([.. keys, key]));
            }
        }

        Assert.Equal(AllSquares, reached.Count);
    }

    [Fact]
    public void AnEmptySquareIsShownButGivesNothing()
    {
        grids.Fill([0]);
        Step(Right);
        Step(Right);
        Assert.Equal((1, null), (drag.KeyPlace, drag.Pointed));
        Step(Choose);
        Assert.Null(drag.Carried);
    }

    [Fact]
    public void TheNextKeyLeavesOutEmptySquares()
    {
        grids.Fill([0, 7, 30]);
        Step(Right);
        Assert.Equal([7, 30, 0], new[] { 1, 1, 1 }.Select(steps => Point(new DragInput { ScreenSize = Screen, StepsToNext = steps })));
    }

    [Fact]
    public void AKeyGoesOnFromWhereTheMouseIs()
    {
        grids.Fill([4]);
        Step(new DragInput { ScreenSize = Screen, MousePosition = grids.GetCenter(4, Screen), HasMouseMoved = true });
        Assert.Equal((4, null), (drag.Pointed, drag.KeyPlace));
        Step(Right);
        Assert.Equal(5, drag.KeyPlace);
    }

    [Fact]
    public void AThingIsPickedUpWhereItLiesAndDroppedAPlaceFarther()
    {
        grids.Fill([4]);
        Step(Right);
        Step(Right);
        Step(Down);
        Step(Choose);
        Assert.Equal((4, 4, true), (drag.Carried, drag.Place, drag.IsAccepted));
        Step(Right);
        Assert.Equal(new DragResult<int, int>(DragEnd.Dropped, 4, 5), Step(Choose));
    }

    [Fact]
    public void ACarriedThingLeavesOutPlacesThatDoNotAcceptIt()
    {
        grids.Fill([0]);
        grids.Closed.UnionWith(Enumerable.Range(1, BagSquares - 1));
        Step(Right);
        Step(Choose);
        Step(Right);
        Assert.Equal(BagSquares, drag.Place);
    }

    [Fact]
    public void AfterADropTheKeysAreAtTheNewSquareAndOtherwiseAtTheOldOne()
    {
        grids.Fill([4]);
        Step(Right);
        Step(Right);
        Step(Down);
        Assert.Equal(4, drag.Pointed);
        Step(Choose);
        Step(Down);
        Step(new DragInput { ScreenSize = Screen, IsBackPressed = true });
        Assert.Equal(4, drag.KeyPlace);
        Step(Choose);
        Step(Down);
        Step(Choose);
        Assert.Equal(7, drag.KeyPlace);
    }

    [Fact]
    public void WhenTheSquareOfTheKeysIsGoneTheyAreAtTheFirst()
    {
        Step(Right);
        Step(Down);
        Assert.Equal(3, drag.KeyPlace);
        grids.Shrink(3);
        Step(new DragInput { ScreenSize = Screen });
        Assert.Equal(0, drag.KeyPlace);
    }

    [Fact]
    public void AGameWithoutPlacesOnThePictureSaysWhatIsMissing()
    {
        ArgumentException mistake = Assert.Throws<ArgumentException>(() => drag.Step(Right, new NoMap()));
        Assert.Contains("IDragMap", mistake.Message);
        Assert.Contains("ScreenSize", Assert.Throws<ArgumentException>(() => drag.Step(new DragInput { StepsUp = 1 }, grids)).Message);
        Assert.Contains("StepsRight is 2", Assert.Throws<ArgumentException>(() => drag.Step(Right with { StepsRight = 2 }, grids)).Message);
    }

    [Fact]
    public void GoingThroughTheGridsMakesNoGarbage()
    {
        grids.Fill(Enumerable.Range(0, AllSquares));
        DragInput[] keys = [Right, Choose, Down, Right, Choose, Left, Up];

        GarbageCheck.AssertMakesNone(() =>
        {
            foreach (DragInput key in keys)
            {
                _ = drag.Step(key, grids);
            }
        });
    }

    private int? Point(DragInput key)
    {
        Step(key);
        return drag.Pointed;
    }

    private DragResult<int, int> Step(DragInput input)
    {
        return drag.Step(input, grids);
    }

    private sealed class TwoGrids : IDragMap<int, int>
    {
        private const float SquareSize = 60f;
        private int[] things = [];

        public HashSet<int> Closed { get; } = [];

        public IReadOnlyList<int> Things => things;

        public IReadOnlyList<int> Places { get; private set; } = [.. Enumerable.Range(0, AllSquares)];

        public void Shrink(int squares)
        {
            Places = [.. Enumerable.Range(0, squares)];
        }

        public void Fill(IEnumerable<int> squares)
        {
            things = [.. squares];
        }

        public int? GetThingAt(int place)
        {
            return Array.IndexOf(things, place) >= 0 ? place : null;
        }

        public Vector2 GetCenter(int place, ScreenSize screen)
        {
            return place < BagSquares
                ? new Vector2(200f + (place % 3 * SquareSize), 200f + (place / 3 * SquareSize))
                : new Vector2(500f + ((place - BagSquares) % 8 * SquareSize), 180f + ((place - BagSquares) / 8 * SquareSize));
        }

        public int? FindThing(Vector2 mouse, ScreenSize screen)
        {
            int[] below = [.. things.Where(thing => Vector2.Distance(GetCenter(thing, screen), mouse) < SquareSize / 2f)];
            return below.Length > 0 ? below[0] : null;
        }

        public int? FindPlace(Vector2 mouse, ScreenSize screen)
        {
            return FindThing(mouse, screen);
        }

        public bool CanDrop(int thing, int place)
        {
            return !Closed.Contains(place);
        }
    }

    private sealed class NoMap : IDragGame<int, int>
    {
        public IReadOnlyList<int> Things { get; } = [0];

        public IReadOnlyList<int> Places { get; } = [0];

        public int? FindThing(Vector2 mouse, ScreenSize screen)
        {
            return null;
        }

        public int? FindPlace(Vector2 mouse, ScreenSize screen)
        {
            return null;
        }

        public bool CanDrop(int thing, int place)
        {
            return true;
        }
    }
}
