// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Grids.Tests;

public sealed class GridSightTests
{
    private const int Columns = 15;
    private const int Rows = 13;

    [Fact]
    public void OnOpenGroundEverythingUpToTheDistanceIsSeen()
    {
        bool[] seen = Look(new HashSet<GridPlace>(), new GridArea(new GridPlace(7, 6), 1), 5);

        for (int index = 0; index < seen.Length; index++)
        {
            GridPlace tile = GetTile(index);
            Assert.Equal(tile.GetStepsTo(new GridPlace(7, 6)) <= 5, seen[index]);
        }
    }

    [Fact]
    public void AWallIsSeenAndHidesWhatIsStraightBehindIt()
    {
        bool[] seen = Look([new GridPlace(9, 6)], new GridArea(new GridPlace(7, 6), 1), 5);

        Assert.True(IsSeen(seen, 9, 6));
        Assert.False(IsSeen(seen, 10, 6));
        Assert.False(IsSeen(seen, 11, 6));
        Assert.True(IsSeen(seen, 10, 7));
    }

    [Fact]
    public void ACornerCanBeLookedAroundButNotTwice()
    {
        // A wall goes up from the tile beside whoever looks, so what is far behind it stays hidden.
        HashSet<GridPlace> walls = [.. Enumerable.Range(6, 7).Select(row => new GridPlace(8, row))];

        bool[] seen = Look(walls, new GridArea(new GridPlace(7, 6), 1), 5);

        Assert.True(IsSeen(seen, 8, 5));
        Assert.True(IsSeen(seen, 9, 5));
        Assert.False(IsSeen(seen, 9, 6));
        Assert.False(IsSeen(seen, 9, 8));
    }

    [Fact]
    public void SomebodyLargeSeesFromEachOfTheirTiles()
    {
        bool[] large = Look([new GridPlace(8, 6)], new GridArea(new GridPlace(6, 6), 2), 5);
        bool[] small = Look([new GridPlace(8, 6)], new GridArea(new GridPlace(7, 6), 1), 5);

        Assert.False(IsSeen(small, 9, 6));
        Assert.True(IsSeen(large, 9, 7));
        Assert.True(IsSeen(large, 1, 6));
    }

    [Fact]
    public void NobodySeesFartherThanTheTreeOfLinesGoes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Look(new HashSet<GridPlace>(), new GridArea(default, 1), GridSight.MostDistance + 1));
    }

    [Fact]
    public void WhoeverLooksMustBeInTheMap()
    {
        Assert.Throws<ArgumentException>(() => Look([], new GridArea(new GridPlace(Columns - 1, 0), 2), 5));
        Assert.Throws<ArgumentException>(() => Look([], new GridArea(default, 0), 5));
    }

    [Fact]
    public void IfASeesBThenBSeesA()
    {
        Parallel.For(0, 150, number =>
        {
            HashSet<GridPlace> walls = CreateWalls(number);
            int distance = 1 + (number % 8);
            bool[][] seenFrom = [.. Enumerable.Range(0, Columns * Rows).Select(
                index => Look(walls, new GridArea(GetTile(index), 1), distance))];

            for (int first = 0; first < seenFrom.Length; first++)
            {
                for (int second = 0; second < first; second++)
                {
                    Assert.True(
                        seenFrom[first][second] == seenFrom[second][first],
                        $"On map {number}, {GetTile(first)} and {GetTile(second)} do not agree at the distance {distance}.");
                }
            }
        });
    }

    /// <summary>This keeps a side from finding out that something has changed where it does not look.</summary>
    [Fact]
    public void AChangeAtATileThatIsNotSeenNeverChangesWhatIsSeen()
    {
        Parallel.For(0, 600, number =>
        {
            Random random = new(number);
            HashSet<GridPlace> walls = CreateWalls(number);
            GridArea from = new(new GridPlace(random.Next(Columns), random.Next(Rows)), 1);
            bool[] before = Look(walls, from, 6);

            for (int index = 0; index < before.Length; index++)
            {
                if (!before[index] && random.Next(2) == 0 && !walls.Remove(GetTile(index)))
                {
                    walls.Add(GetTile(index));
                }
            }

            Assert.Equal(before, Look(walls, from, 6));
        });
    }

    /// <summary>
    /// Finds the same in another way: it draws many lines between points of the two tiles. Whatever such a line reaches must be seen.
    /// </summary>
    [Fact]
    public void WhateverAStraightLineReachesIsSeen()
    {
        int reached = 0;

        Parallel.For(0, 60, number =>
        {
            Random random = new(number);
            HashSet<GridPlace> walls = CreateWalls(number);
            GridPlace from = new(random.Next(Columns), random.Next(Rows));
            bool[] seen = Look(walls, new GridArea(from, 1), 6);

            for (int index = 0; index < seen.Length; index++)
            {
                GridPlace to = GetTile(index);

                if (from.GetStepsTo(to) <= 6 && IsReachedByALine(walls, from, to, random))
                {
                    Interlocked.Increment(ref reached);
                    Assert.True(seen[index], $"On map {number}, a line leads from {from} to {to}, but it is not seen.");
                }
            }
        });

        Assert.True(reached > 500, $"Only {reached} tiles were reached.");
    }

    [Fact]
    public void LookingMakesNoGarbage()
    {
        TestCover cover = new(CreateWalls(1));
        bool[] seen = new bool[Columns * Rows];

        GarbageCheck.AssertMakesNone(() => GridSight.MarkSeen(cover, new GridArea(new GridPlace(3, 3), 1), 7, Columns, seen));
    }

    private static bool IsReachedByALine(HashSet<GridPlace> walls, GridPlace from, GridPlace to, Random random)
    {
        for (int attempt = 0; attempt < 60; attempt++)
        {
            Vector2 start = new(from.Column + random.NextSingle(), from.Row + random.NextSingle());
            Vector2 end = new(to.Column + random.NextSingle(), to.Row + random.NextSingle());

            if (ListTilesOnLine(start, end).All(tile => tile == from || tile == to || !walls.Contains(tile)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Lists the tiles below a line, by where it crosses the lines of the grid.</summary>
    private static IEnumerable<GridPlace> ListTilesOnLine(Vector2 start, Vector2 end)
    {
        Vector2 way = end - start;
        IEnumerable<float> crossings = Enumerable.Range(0, Columns + 1).Select(column => (column - start.X) / way.X)
            .Concat(Enumerable.Range(0, Rows + 1).Select(row => (row - start.Y) / way.Y))
            .Where(share => share is > 0f and < 1f)
            .Append(0f)
            .Append(1f)
            .Order();
        return crossings.Zip(crossings.Skip(1), (first, second) => start + (way * (first + second) / 2f))
            .Select(middle => new GridPlace((int)MathF.Floor(middle.X), (int)MathF.Floor(middle.Y)));
    }

    private static HashSet<GridPlace> CreateWalls(int number)
    {
        Random random = new(number);
        int share = random.Next(3, 12);
        return [.. Enumerable.Range(0, Columns * Rows).Where(_ => random.Next(share) == 0).Select(GetTile)];
    }

    private static bool[] Look(HashSet<GridPlace> walls, GridArea from, int distance)
    {
        bool[] seen = new bool[Columns * Rows];
        GridSight.MarkSeen(new TestCover(walls), from, distance, Columns, seen);
        return seen;
    }

    private static bool IsSeen(bool[] seen, int column, int row)
    {
        return seen[(row * Columns) + column];
    }

    private static GridPlace GetTile(int index)
    {
        return new GridPlace(index % Columns, index / Columns);
    }

    private readonly struct TestCover(HashSet<GridPlace> walls) : IGridCover
    {
        public bool Contains(GridPlace tile)
        {
            return tile.Column is >= 0 and < Columns && tile.Row is >= 0 and < Rows;
        }

        public bool Hides(GridPlace tile)
        {
            return walls.Contains(tile);
        }
    }
}
