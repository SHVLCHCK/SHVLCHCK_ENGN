// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.TurnedEarth.Tests.Grid;

public sealed class GridAreaTests
{
    [Fact]
    public void AnAreaBeginsAtItsLowerLeftTile()
    {
        GridArea area = new(new GridPlace(3, 5), 2);

        GridPlace[] tiles = [.. Enumerable.Range(0, area.TileCount).Select(area.GetTile)];

        Assert.Equal([new GridPlace(3, 5), new GridPlace(4, 5), new GridPlace(3, 6), new GridPlace(4, 6)], tiles);
        Assert.All(tiles, tile => Assert.True(area.Contains(tile)));
        Assert.False(area.Contains(new GridPlace(5, 5)));
        Assert.False(area.Contains(new GridPlace(3, 4)));
    }

    /// <summary>The area covers the tiles 3 and 4 in both directions.</summary>
    [Theory]
    [InlineData(5, 3, 1, "Right")]
    [InlineData(5, 4, 1, "Right")]
    [InlineData(2, 4, 1, "Left")]
    [InlineData(4, 5, 1, "Up")]
    [InlineData(3, 2, 1, "Down")]
    [InlineData(5, 2, 2, "Right")]
    [InlineData(1, 4, 2, "Left")]
    [InlineData(2, 5, 2, "Up")]
    [InlineData(4, 1, 2, "Down")]
    [InlineData(5, 5, 1, null)]
    [InlineData(2, 2, 1, null)]
    [InlineData(5, 5, 2, null)]
    [InlineData(6, 3, 1, null)]
    [InlineData(4, 4, 1, null)]
    public void AnAreaKnowsOnWhichSideAnotherOneTouchesIt(int column, int row, int size, string? side)
    {
        GridArea area = new(new GridPlace(3, 3), 2);

        Assert.Equal(side, area.FindSideOf(new GridArea(new GridPlace(column, row), size))?.ToString());
    }
}
