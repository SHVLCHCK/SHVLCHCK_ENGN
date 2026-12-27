// 261227_code
// 261227_documentation
namespace Shvlchck.TileMaps.Tests;

/// <summary>Ground that is put together from quarters of tiles.</summary>
public sealed class GroundLayoutTests
{
    private static readonly TileQuarter LowerLeft = new(IsRight: false, IsUpper: false);
    private static readonly TileQuarter UpperLeft = new(IsRight: false, IsUpper: true);
    private static readonly TileQuarter UpperRight = new(IsRight: true, IsUpper: true);

    [Theory]
    [InlineData(true, true, true, QuarterCase.Inside)]
    [InlineData(true, true, false, QuarterCase.InnerCorner)]
    [InlineData(true, false, true, QuarterCase.LevelEdge)]
    [InlineData(false, true, true, QuarterCase.UprightEdge)]
    [InlineData(false, false, true, QuarterCase.OuterCorner)]
    public void TheNeighborsOfAQuarterDecideItsEdges(bool goesOnAtSide, bool goesOnAtEnd, bool goesOnAtCorner, QuarterCase expected)
    {
        Assert.Equal(expected, TileQuarter.FindCase(goesOnAtSide, goesOnAtEnd, goesOnAtCorner));
    }

    [Fact]
    public void AGroundEndsAtOtherGroundAndGoesOnBelowAWall()
    {
        GroundLayout layout = new(new DrawnTiles("....", ".~~#", ".~~."));

        Assert.Equal(QuarterCase.Inside, layout.FindCaseOfGround("~", 1, 0, UpperRight));
        Assert.Equal(QuarterCase.UprightEdge, layout.FindCaseOfGround("~", 1, 1, LowerLeft));
        Assert.Equal(QuarterCase.OuterCorner, layout.FindCaseOfGround("~", 1, 1, UpperLeft));
        Assert.Equal(QuarterCase.LevelEdge, layout.FindCaseOfGround("~", 2, 1, UpperRight));
    }

    [Fact]
    public void AGroundGoesOnPastTheEdgeOfTheMap()
    {
        GroundLayout layout = new(new DrawnTiles("~~", "~~"));

        Assert.All(TileQuarter.All, quarter => Assert.Equal(QuarterCase.Inside, layout.FindCaseOfGround("~", 0, 0, quarter)));
        Assert.Null(layout.GetGround(-1, 0));
        Assert.Null(layout.GetGround(0, 2));
    }

    [Fact]
    public void AWallHasEdgesOnlyWhereItEnds()
    {
        GroundLayout layout = new(new DrawnTiles("...", "##.", "##."));

        Assert.Equal(QuarterCase.Inside, layout.FindCaseOfWall(0, 0, UpperRight));
        Assert.Equal(QuarterCase.OuterCorner, layout.FindCaseOfWall(1, 1, UpperRight));
        Assert.Equal((true, false), (layout.IsWall(1, 1), layout.IsWall(2, 1)));
    }

    /// <summary>Somebody digs a ditch in the middle of a battle, and the ditch beside it must open to it at once.</summary>
    [Fact]
    public void ChangedGroundHasNewEdgesAtOnce()
    {
        DrawnTiles tiles = new("...", ".u.", "...");
        GroundLayout layout = new(tiles);
        Assert.Equal(QuarterCase.OuterCorner, layout.FindCaseOfGround("u", 1, 1, UpperRight));

        tiles.Set(2, 1, 'u');

        Assert.Equal(QuarterCase.LevelEdge, layout.FindCaseOfGround("u", 1, 1, UpperRight));
    }

    [Fact]
    public void LookingForEdgesMakesNoGarbage()
    {
        GroundLayout layout = new(new DrawnTiles("~.", "~~"));
        LookEverywhere();
        long before = GC.GetAllocatedBytesForCurrentThread();

        LookEverywhere();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        void LookEverywhere()
        {
            for (int index = 0; index < TileQuarter.All.Count; index++)
            {
                layout.FindCaseOfGround("~", 0, 0, TileQuarter.All[index]);
                layout.FindCaseOfWall(0, 0, TileQuarter.All[index]);
            }
        }
    }

    /// <summary>Tiles from a drawing. Each letter is a ground, a dot is the usual one, and # is a wall.</summary>
    private sealed class DrawnTiles(params string[] rows) : IGroundTiles
    {
        private readonly string?[] names = [.. rows.Reverse().SelectMany(row => row).Select(letter => letter == '.' ? null : letter.ToString())];

        public int Columns { get; } = rows[0].Length;

        public int Rows { get; } = rows.Length;

        public string? GetGround(int column, int row)
        {
            return names[(row * Columns) + column];
        }

        public bool IsWall(int column, int row)
        {
            return column >= 0 && column < Columns && row >= 0 && row < Rows && names[(row * Columns) + column] == "#";
        }

        public void Set(int column, int row, char letter)
        {
            names[(row * Columns) + column] = letter.ToString();
        }
    }
}
