// 270101_code
// 270101_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Grids.Tests;

public sealed class GridWaysTests
{
    [Fact]
    public void SlowTilesTakeMoreSteps()
    {
        GridWays ways = Find("1291", new GridPlace(0, 0), size: 1, mostSteps: 12);

        Assert.Equal([0, 2, 11, 12], Enumerable.Range(0, 4).Select(column => ways.GetSteps(new GridPlace(column, 0))));
    }

    [Fact]
    public void AWayAroundIsTakenWhenItIsShorter()
    {
        GridWays ways = Find(
            """
            111
            191
            """,
            new GridPlace(0, 0),
            size: 1,
            mostSteps: 20);
        List<GridPlace> way = [];

        ways.CopyWay(new GridPlace(2, 0), way);

        Assert.Equal([new(0, 0), new(0, 1), new(1, 1), new(2, 1), new(2, 0)], way);
        Assert.Equal(4, ways.GetSteps(new GridPlace(2, 0)));
    }

    /// <summary>The place to the right is nearer as a bird flies, but the way to it is longer.</summary>
    [Fact]
    public void TheFirstStepLeadsToTheNearestWantedPlace()
    {
        GridWays ways = Find("111191", new GridPlace(3, 0), size: 1, mostSteps: 20);

        Assert.Equal(GridDirection.Left, ways.FindFirstStep(place => place.Column is 0 or 5));
        Assert.Equal(GridDirection.Right, ways.FindFirstStep(place => place.Column is 5));
        Assert.Null(ways.FindFirstStep(place => place.Column == 3));
        Assert.Null(ways.FindFirstStep(place => place.Column == 9));
    }

    [Theory]
    [InlineData(1, 2, GridDirection.Up)]
    [InlineData(1, 0, GridDirection.Down)]
    [InlineData(0, 1, GridDirection.Left)]
    [InlineData(2, 1, GridDirection.Right)]
    public void TheFirstStepCanGoEveryWay(int column, int row, GridDirection expected)
    {
        GridWays ways = Find("111\n111\n111", new GridPlace(1, 1), size: 1, mostSteps: 9);

        Assert.Equal(expected, ways.FindFirstStep(place => place == new GridPlace(column, row)));
    }

    [Fact]
    public void BeforeTheFirstSearchThereIsNoFirstStep()
    {
        Assert.Null(new GridWays(3, 3).FindFirstStep(_ => true));
    }

    [Fact]
    public void NothingFurtherThanTheStepsIsReached()
    {
        GridWays ways = Find("11111", new GridPlace(0, 0), size: 1, mostSteps: 3);

        Assert.True(ways.IsReached(new GridPlace(3, 0)));
        Assert.False(ways.IsReached(new GridPlace(4, 0)));
        Assert.False(ways.IsReached(new GridPlace(-1, 0)));
        Assert.Throws<ArgumentException>(() => ways.GetSteps(new GridPlace(4, 0)));
        Assert.Throws<ArgumentException>(() => ways.CopyWay(new GridPlace(4, 0), []));
    }

    [Fact]
    public void SomebodyLargeDoesNotFitThroughAGapOfOneTile()
    {
        const string Map =
            """
            11#11
            11111
            11#11
            """;

        Assert.True(Find(Map, new GridPlace(0, 0), size: 1, mostSteps: 20).IsReached(new GridPlace(4, 0)));
        Assert.False(Find(Map, new GridPlace(0, 0), size: 2, mostSteps: 20).IsReached(new GridPlace(3, 0)));
    }

    [Fact]
    public void SomebodyLargePaysForTheSlowestTile()
    {
        GridWays ways = Find(
            """
            1111
            1112
            """,
            new GridPlace(0, 0),
            size: 2,
            mostSteps: 9);

        Assert.Equal((1, 3), (ways.GetSteps(new GridPlace(1, 0)), ways.GetSteps(new GridPlace(2, 0))));
    }

    [Fact]
    public void AWayEndsOnATileThatHoldsWhoeverEntersIt()
    {
        TestGround ground = new([1, 1, 1, 1], columns: 4, end: new GridPlace(2, 0));
        GridWays ways = new(4, 1);

        ways.Find(ground, new GridPlace(0, 0), int.MaxValue);
        Assert.True(ways.IsReached(new GridPlace(2, 0)));
        Assert.False(ways.IsReached(new GridPlace(3, 0)));

        // Whoever begins there can go on.
        ways.Find(ground, new GridPlace(2, 0), int.MaxValue);
        Assert.Equal(4, ways.Reached.Length);
    }

    [Fact]
    public void NumbersThatMakeNoSenseAreRefused()
    {
        GridWays ways = new(4, 1);
        TestGround ground = new([1, 1, 1, 1], columns: 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => new GridWays(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ways.Find(ground, new GridArea(default, 0), mostSteps: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ways.Find(ground, new GridPlace(0, 0), mostSteps: -1));
        Assert.False(ways.IsReached(new GridPlace(0, 0)));
    }

    [Fact]
    public void AStartOutsideTheMapIsAMistake()
    {
        Assert.Throws<ArgumentException>(() => Find("11", new GridPlace(1, 0), size: 2, mostSteps: 1));
    }

    /// <summary>One <see cref="GridWays"/> serves all maps, so that something left from the search before would show too.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ASimplerCalculationFindsTheSameOnRandomMaps(int size)
    {
        const int Columns = 13;
        const int Rows = 9;
        GridWays ways = new(Columns, Rows);
        List<GridPlace> way = [];
        Random random = new(size);
        int reachedPlaces = 0;

        for (int map = 0; map < 1500; map++)
        {
            int[] costs = [.. Enumerable.Range(0, Columns * Rows).Select(_ => random.Next(8) == 0 ? GridWays.Closed : random.Next(5))];
            GridPlace start = new(random.Next(Columns - size + 1), random.Next(Rows - size + 1));
            int mostSteps = random.Next(25);
            TestGround ground = new(costs, Columns);

            ways.Find(ground, new GridArea(start, size), mostSteps);
            int[,] expected = SimpleWays.Find(Columns, Rows, (column, row) => costs[(row * Columns) + column], start, size);

            for (int column = 0; column < Columns; column++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    GridPlace place = new(column, row);
                    bool isExpected = expected[column, row] <= mostSteps;
                    Assert.Equal(isExpected, ways.IsReached(place));

                    if (isExpected)
                    {
                        Assert.Equal(expected[column, row], ways.GetSteps(place));
                        ways.CopyWay(place, way);
                        AssertLeads(ground, way, start, place, size, expected[column, row]);
                        reachedPlaces++;
                    }
                }
            }

            AssertIsInOrder(ways);
        }

        Assert.True(reachedPlaces > 5_000, $"The maps were too closed to check anything: {reachedPlaces}.");
    }

    [Fact]
    public void SearchingMakesNoGarbage()
    {
        TestGround ground = new([.. Enumerable.Repeat(1, 400)], columns: 20);
        GridWays ways = new(20, 20);

        GarbageCheck.AssertMakesNone(() => ways.Find(ground, new GridArea(new GridPlace(10, 10), 2), mostSteps: 40));
    }

    private static GridWays Find(string drawing, GridPlace start, int size, int mostSteps)
    {
        string[] rows = [.. drawing.ReplaceLineEndings("\n").Split('\n').Reverse()];
        int[] costs = [.. rows.SelectMany(row => row).Select(character => character == '#' ? GridWays.Closed : character - '0')];
        GridWays ways = new(rows[0].Length, rows.Length);
        ways.Find(new TestGround(costs, rows[0].Length), new GridArea(start, size), mostSteps);
        return ways;
    }

    private static void AssertLeads(TestGround ground, List<GridPlace> way, GridPlace start, GridPlace end, int size, int steps)
    {
        Assert.Equal((start, end), (way[0], way[^1]));
        int total = 0;

        foreach ((GridPlace from, GridPlace to) in way.Zip(way.Skip(1)))
        {
            Assert.Equal(1, Math.Abs(from.Column - to.Column) + Math.Abs(from.Row - to.Row));
            GridArea area = new(to, size);
            int[] costs = [.. Enumerable.Range(0, area.TileCount).Select(index => ground.GetSteps(area.GetTile(index)))];
            Assert.True(costs.Min() >= 0);
            total += costs.Max();
        }

        Assert.Equal(steps, total);
    }

    private static void AssertIsInOrder(GridWays ways)
    {
        int[] steps = [.. ways.Reached.ToArray().Select(ways.GetSteps)];
        Assert.Equal(steps.Order(), steps);
        Assert.Equal(ways.Reached.Length, ways.Reached.ToArray().Distinct().Count());
    }

    /// <param name="end">The tile that ends every way, or null.</param>
    private readonly struct TestGround(int[] costs, int columns, GridPlace? end = null) : IGridGround
    {
        public int GetSteps(GridPlace tile)
        {
            return costs[(tile.Row * columns) + tile.Column];
        }

        public bool EndsWay(GridPlace tile)
        {
            return tile == end;
        }
    }
}
