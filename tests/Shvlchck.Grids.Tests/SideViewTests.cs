// 270101_code
// 270101_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Grids.Tests;

/// <summary>What a side knows: everything that it may know, and nothing else.</summary>
public sealed class SideViewTests
{
    private const int Columns = 14;
    private const int Rows = 10;

    [Fact]
    public void BeforeTheFirstLookNothingIsKnown()
    {
        SideView<int, Name> view = new(side: 0, Columns, Rows);

        Assert.All(ListTiles(), tile => Assert.Equal(default, view.GetTile(tile)));
        Assert.Equal(0, view.Pieces.Length);
        Assert.False(view.Sees(new GridArea(new GridPlace(0, 0), 3)));
    }

    [Fact]
    public void WhatWasSeenIsRememberedAsItWasThen()
    {
        TestWorld world = new();
        int scout = world.Add(side: 0, column: 2, row: 5, distance: 3);
        GridPlace door = new(4, 5);
        world.Tiles[GetIndex(door)] = 7;
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        Assert.True(view.Look(world.AsWorld()));
        Assert.Equal(new SeenTile<int>(TileKnowledge.Seen, 7), view.GetTile(door));

        world.Move(scout, 10, 5);
        view.Look(world.AsWorld());
        world.Tiles[GetIndex(door)] = 8;
        view.Look(world.AsWorld());

        Assert.Equal(new SeenTile<int>(TileKnowledge.Remembered, 7), view.GetTile(door));
        Assert.Equal(default, view.GetTile(new GridPlace(0, 0)));
        world.Move(scout, 3, 5);
        Assert.True(view.Look(world.AsWorld()));
        Assert.Equal(new SeenTile<int>(TileKnowledge.Seen, 8), view.GetTile(door));
        Assert.False(view.Look(world.AsWorld()));
    }

    [Fact]
    public void OnlyWhoIsInSightOrWellKnownIsInTheView()
    {
        TestWorld world = new();
        world.Add(side: 0, column: 2, row: 5, distance: 3);
        int near = world.Add(side: 1, column: 4, row: 5, distance: 3);
        int far = world.Add(side: 1, column: 12, row: 5, distance: 3);
        int loud = world.Add(side: 2, column: 12, row: 8, distance: 0);
        world.Pieces[loud] = world.Pieces[loud] with { IsKnownToAll = true };
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        view.Look(world.AsWorld());

        Assert.Equal([0, near, loud], view.Pieces.ToArray().Select(piece => piece.Number));
        Assert.Null(view.FindPiece(far));
        Assert.Null(view.FindPieceAt(new GridPlace(12, 5)));
        Assert.Equal(near, view.FindPieceAt(new GridPlace(4, 5))!.Value.Number);

        // Each side only learns what the game tells it.
        Assert.Equal(new Name("0 as 0 sees it"), view.FindPiece(0)!.Value.What);
        Assert.Equal(new Name("1 as 0 sees it"), view.FindPiece(near)!.Value.What);

        world.Pieces[near] = world.Pieces[near] with { IsHere = false };
        view.Look(world.AsWorld());
        Assert.Null(view.FindPiece(near));
    }

    [Fact]
    public void SomebodyLargeIsSeenWhenOneOfTheirTilesIs()
    {
        TestWorld world = new();
        world.Add(side: 0, column: 2, row: 5, distance: 3);
        world.Pieces.Add(new SightPiece(1, new GridArea(new GridPlace(5, 5), 2), 3));
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        view.Look(world.AsWorld());

        Assert.Equal(TileKnowledge.Hidden, view.GetTile(new GridPlace(6, 5)).Sight);
        Assert.Equal(1, view.FindPieceAt(new GridPlace(6, 5))!.Value.Number);
    }

    [Fact]
    public void ASideCanSeeEverything()
    {
        TestWorld world = new();
        world.Add(side: 1, column: 12, row: 5, distance: 1);
        SideView<int, Name> view = new(side: 0, Columns, Rows) { SeesEverything = true };
        view.Look(world.AsWorld());

        Assert.All(ListTiles(), tile => Assert.Equal(TileKnowledge.Seen, view.GetTile(tile).Sight));
        Assert.Equal(1, view.Pieces.Length);
    }

    [Fact]
    public void AMapThatWasFoundOrSavedIsRemembered()
    {
        TestWorld world = new();
        world.Add(side: 0, column: 2, row: 5, distance: 1);
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        view.Look(world.AsWorld());

        view.Remember(new GridPlace(9, 9), 5);
        view.Remember(new GridPlace(2, 5), 5);

        Assert.Equal(new SeenTile<int>(TileKnowledge.Remembered, 5), view.GetTile(new GridPlace(9, 9)));
        Assert.Equal(new SeenTile<int>(TileKnowledge.Seen, 0), view.GetTile(new GridPlace(2, 5)));
        view.Clear();
        Assert.True(view.IsSameAs(new SideView<int, Name>(side: 0, Columns, Rows)));
    }

    /// <summary>
    /// Plays thousands of random moves. Before each look, a second world gets other walls, doors and enemies wherever the side does not
    /// look. The side must not be able to tell the two apart.
    /// </summary>
    [Fact]
    public void AChangeThatNobodySeesNeverChangesTheView()
    {
        int hiddenChanges = 0;

        Parallel.For(0, 40, number =>
        {
            Random random = new(number);
            TestWorld world = TestWorld.CreateRandom(random);
            SideView<int, Name> view = new(side: 0, Columns, Rows);
            SideView<int, Name> other = new(side: 0, Columns, Rows);
            view.Look(world.AsWorld());

            for (int move = 0; move < 100; move++)
            {
                world.MoveSomebody(random);
                other.CopyFrom(view);
                view.Look(world.AsWorld());

                TestWorld changed = world.Copy();
                Interlocked.Add(ref hiddenChanges, changed.ChangeWhatIsHidden(view, random));
                other.Look(changed.AsWorld());

                Assert.True(view.IsSameAs(other), $"In game {number}, move {move} tells the side something that it does not see.");
                AssertSaysNothingAboutHiddenTiles(view);
            }
        });

        Assert.True(hiddenChanges > 10_000, $"Only {hiddenChanges} hidden things changed.");
    }

    [Fact]
    public void ACopyIsTheSameAndThenGoesItsOwnWay()
    {
        TestWorld world = TestWorld.CreateRandom(new Random(3));
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        view.Look(world.AsWorld());
        SideView<int, Name> copy = new(side: 0, Columns, Rows);
        copy.CopyFrom(view);
        Assert.True(copy.IsSameAs(view));

        copy.SeesEverything = true;
        copy.Look(world.AsWorld());

        Assert.False(copy.IsSameAs(view));
        Assert.Contains(ListTiles(), tile => view.GetTile(tile).Sight == TileKnowledge.Hidden);
    }

    [Fact]
    public void AWrongCopyOrTileIsReported()
    {
        SideView<int, Name> view = new(side: 0, Columns, Rows);

        Assert.Throws<ArgumentException>(() => view.CopyFrom(new SideView<int, Name>(side: 1, Columns, Rows)));
        Assert.Throws<ArgumentException>(() => view.CopyFrom(new SideView<int, Name>(side: 0, Rows, Columns)));
        Assert.Throws<ArgumentOutOfRangeException>(() => view.GetTile(new GridPlace(Columns, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SideView<int, Name>(side: 0, 0, Rows));
    }

    [Fact]
    public void LookingAndCopyingMakeNoGarbage()
    {
        TestWorld world = TestWorld.CreateRandom(new Random(5));
        SideView<int, Name> view = new(side: 0, Columns, Rows);
        SideView<int, Name> copy = new(side: 0, Columns, Rows);

        GarbageCheck.AssertMakesNone(() =>
        {
            view.Look(world.AsWorld());
            copy.CopyFrom(view);
            _ = copy.IsSameAs(view);
        });
    }

    private static void AssertSaysNothingAboutHiddenTiles(SideView<int, Name> view)
    {
        foreach (GridPlace tile in ListTiles().Where(tile => view.GetTile(tile).Sight == TileKnowledge.Hidden))
        {
            Assert.Equal(0, view.GetTile(tile).Tile);
        }

        foreach (SeenPiece<Name> piece in view.Pieces)
        {
            Assert.True(piece.Side == view.Side || view.Sees(piece.Area));
        }
    }

    private static int GetIndex(GridPlace tile)
    {
        return (tile.Row * Columns) + tile.Column;
    }

    private static IEnumerable<GridPlace> ListTiles()
    {
        return Enumerable.Range(0, Columns * Rows).Select(index => new GridPlace(index % Columns, index / Columns));
    }

    private readonly record struct Name(string Text);

    /// <summary>A game that knows everything. A tile with the number 1 is a wall, and the other numbers are anything else.</summary>
    private sealed class TestWorld
    {
        private const int Wall = 1;

        public int[] Tiles { get; private init; } = new int[Columns * Rows];

        public List<SightPiece> Pieces { get; private init; } = [];

        private string[] Descriptions { get; } = [.. Enumerable.Range(0, 20).Select(number => $"{number} as 0 sees it")];

        public static TestWorld CreateRandom(Random random)
        {
            TestWorld world = new() { Tiles = [.. ListTiles().Select(_ => random.Next(6))] };

            for (int number = 0; number < 8; number++)
            {
                world.Add(number % 2, random.Next(Columns), random.Next(Rows), distance: 1 + random.Next(5));
            }

            return world;
        }

        public TestWorld Copy()
        {
            return new TestWorld { Tiles = [.. Tiles], Pieces = [.. Pieces] };
        }

        public View AsWorld()
        {
            return new View(this);
        }

        public int Add(int side, int column, int row, int distance)
        {
            Pieces.Add(new SightPiece(side, new GridArea(new GridPlace(column, row), 1), distance));
            return Pieces.Count - 1;
        }

        public void Move(int number, int column, int row)
        {
            Pieces[number] = Pieces[number] with { Area = new GridArea(new GridPlace(column, row), 1) };
        }

        public void MoveSomebody(Random random)
        {
            Move(random.Next(Pieces.Count), random.Next(Columns), random.Next(Rows));
            Tiles[random.Next(Tiles.Length)] = random.Next(6);
        }

        /// <summary>Changes tiles and enemies, but only from hidden to hidden.</summary>
        public int ChangeWhatIsHidden(SideView<int, Name> view, Random random)
        {
            GridPlace[] unseen = [.. ListTiles().Where(tile => view.GetTile(tile).Sight != TileKnowledge.Seen)];
            int changes = 0;

            foreach (GridPlace tile in unseen.Where(_ => random.Next(2) == 0))
            {
                Tiles[GetIndex(tile)] = random.Next(6);
                changes++;
            }

            for (int number = 0; number < Pieces.Count && unseen.Length > 0; number++)
            {
                if (view.FindPiece(number) is null)
                {
                    GridPlace place = unseen[random.Next(unseen.Length)];
                    Move(number, place.Column, place.Row);
                    changes++;
                }
            }

            return changes;
        }

        public readonly struct View(TestWorld world) : ISightWorld<int, Name>
        {
            public int PieceCount => world.Pieces.Count;

            public bool Contains(GridPlace tile)
            {
                return tile.Column is >= 0 and < Columns && tile.Row is >= 0 and < Rows;
            }

            public bool Hides(GridPlace tile)
            {
                return world.Tiles[GetIndex(tile)] == Wall;
            }

            public int GetTile(GridPlace tile)
            {
                return world.Tiles[GetIndex(tile)];
            }

            public SightPiece GetPiece(int piece)
            {
                return world.Pieces[piece];
            }

            public Name Describe(int piece, int side)
            {
                return new Name(side == 0 ? world.Descriptions[piece] : string.Empty);
            }
        }
    }
}
