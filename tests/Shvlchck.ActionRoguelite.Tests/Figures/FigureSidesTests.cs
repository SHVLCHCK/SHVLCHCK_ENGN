// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Graphics;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

public sealed class FigureSidesTests
{
    private static readonly float[] DrawnSides = [0f, 45f, 90f, 135f, 180f];

    [Theory]
    [InlineData(0f, 0, false)]
    [InlineData(20f, 0, false)]
    [InlineData(25f, 1, false)]
    [InlineData(90f, 2, false)]
    [InlineData(135f, 3, false)]
    [InlineData(180f, 4, false)]
    [InlineData(-180f, 4, false)]
    [InlineData(-45f, 1, true)]
    [InlineData(-90f, 2, true)]
    [InlineData(-135f, 3, true)]
    [InlineData(-170f, 4, false)]
    public void FiveDrawnSidesAreEnoughForEight(float degrees, int index, bool isMirrored)
    {
        Assert.Equal((index, isMirrored), FigureSides.Find(DrawnSides, degrees));
    }

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(1f, 0f, 90f)]
    [InlineData(-1f, 0f, -90f)]
    [InlineData(1f, 1f, 45f)]
    public void TheTurnIsAsTheViewerSeesIt(float x, float z, float degrees)
    {
        Assert.Equal(degrees, FigureSides.GetDegrees(new Vector2(x, z), new Camera()), 0.01f);
    }

    [Fact]
    public void ACameraThatIsTurnedAroundSeesAnotherSide()
    {
        // The camera stands to the right and looks to the left, so whoever looks to the right looks at it.
        Camera camera = new() { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f) };

        Assert.Equal(0f, FigureSides.GetDegrees(Vector2.UnitX, camera), 0.01f);
    }
}
