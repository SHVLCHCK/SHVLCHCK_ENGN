// 261227_code
// 261227_documentation
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

public sealed class PondGroundTests
{
    [Fact]
    public void WaterGetsItsEdgesAndLosesThemWhenThePondGrows()
    {
        TileQuarter upperRight = new(IsRight: true, IsUpper: true);
        bool[,] isWater = new bool[4, 4];
        isWater[1, 1] = true;
        PondGround ground = new(isWater);
        Assert.Equal(new PixelRegion(((int)QuarterCase.OuterCorner * 32) + 16, 0, 16, 16), ground.FindRegion(1, 1, upperRight));

        isWater[2, 1] = isWater[1, 2] = isWater[2, 2] = true;

        Assert.Equal(new PixelRegion(((int)QuarterCase.Inside * 32) + 16, 0, 16, 16), ground.FindRegion(1, 1, upperRight));
    }
}
