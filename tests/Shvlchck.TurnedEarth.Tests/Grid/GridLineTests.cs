// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.TurnedEarth.Tests.Grid;

public sealed class GridLineTests
{
    [Theory]
    [InlineData(3, 0, 1, 0, false)]
    [InlineData(3, 0, 1, 1, true)]
    [InlineData(3, 1, 1, 0, false)]
    [InlineData(3, 1, 2, 1, false)]
    [InlineData(3, 1, 1, 1, true)]
    [InlineData(0, 3, 0, 2, false)]
    public void ATileOnTheLineStopsIt(int toColumn, int toRow, int wallColumn, int wallRow, bool isClear)
    {
        Assert.Equal(isClear, IsClear([new GridPlace(wallColumn, wallRow)], default, new GridPlace(toColumn, toRow)));
    }

    [Fact]
    public void TheTwoEndsDoNotCount()
    {
        Assert.True(IsClear([default, new GridPlace(2, 1)], default, new GridPlace(2, 1)));
        Assert.True(IsClear([default], default, default));
    }

    [Fact]
    public void ACornerIsFreeAsLongAsOneOfItsTwoTilesIs()
    {
        Assert.True(IsClear([new GridPlace(1, 0)], default, new GridPlace(1, 1)));
        Assert.True(IsClear([new GridPlace(0, 1)], default, new GridPlace(1, 1)));
        Assert.False(IsClear([new GridPlace(1, 0), new GridPlace(0, 1)], default, new GridPlace(1, 1)));
    }

    /// <summary>Whoever can be thrown at can throw back, and is seen.</summary>
    [Fact]
    public void ALineIsTheSameFromBothEndsAndWhereItIsClearOneSees()
    {
        for (int number = 0; number < 300; number++)
        {
            Random random = new(number);
            HashSet<GridPlace> walls = [.. Enumerable.Range(0, 100).Where(_ => random.Next(5) == 0).Select(index => new GridPlace(index % 10, index / 10))];
            GridPlace from = new(random.Next(10), random.Next(10));
            GridPlace to = new(random.Next(10), random.Next(10));
            bool isClear = IsClear(walls, from, to);
            bool[] seen = new bool[100];
            GridSight.Mark(new TestView(walls), new GridArea(from, 1), GridSight.MostDistance, 10, seen);

            Assert.Equal(isClear, IsClear(walls, to, from));

            if (isClear && from.GetStepsTo(to) <= GridSight.MostDistance)
            {
                Assert.True(seen[(to.Row * 10) + to.Column], $"On map {number}, the line from {from} to {to} is clear, but it is not seen.");
            }
        }
    }

    private static bool IsClear(HashSet<GridPlace> walls, GridPlace from, GridPlace to)
    {
        return GridLine.IsClear(new TestView(walls), from, to);
    }

    private readonly struct TestView(HashSet<GridPlace> walls) : IGridView
    {
        public bool Contains(GridPlace tile)
        {
            return tile.Column is >= 0 and < 10 && tile.Row is >= 0 and < 10;
        }

        public bool Hides(GridPlace tile)
        {
            return walls.Contains(tile);
        }
    }
}
