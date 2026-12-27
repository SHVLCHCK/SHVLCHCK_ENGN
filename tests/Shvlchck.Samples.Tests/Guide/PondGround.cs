// 261227_code
// 261227_documentation
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Grass with water in it, for the example of ground that fits together.</summary>
internal sealed class PondGround : IGroundTiles
{
    private const int QuarterPixels = 16;

    private readonly bool[,] isWater;
    private readonly GroundLayout layout;

    public PondGround(bool[,] isWater)
    {
        this.isWater = isWater;
        layout = new GroundLayout(this);
    }

    public int Columns => isWater.GetLength(0);

    public int Rows => isWater.GetLength(1);

    // Null is the grass, which lies below everything and needs no edges.
    public string? GetGround(int column, int row)
    {
        return isWater[column, row] ? "water" : null;
    }

    public bool IsWall(int column, int row)
    {
        return false;
    }

    /// <summary>Gives the part of the picture for a quarter of a tile with water.</summary>
    public PixelRegion FindRegion(int column, int row, TileQuarter quarter)
    {
        // The picture has the five cases beside each other. Each is a whole tile, so every quarter finds its own part in it.
        int pattern = (int)layout.FindCaseOfGround("water", column, row, quarter);
        int x = (pattern * 2 * QuarterPixels) + (quarter.IsRight ? QuarterPixels : 0);
        int y = quarter.IsUpper ? 0 : QuarterPixels;
        return new PixelRegion(x, y, QuarterPixels, QuarterPixels);
    }
}
