// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Graphics;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

public sealed class FigureSidesTests
{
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
