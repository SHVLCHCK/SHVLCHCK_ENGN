// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the soft spot below a figure, seen from straight above.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class SoftSpotDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    [Fact]
    public void ASpotIsDarkInItsMiddleAndGetsClearerToItsEdge()
    {
        SoftSpot spot = new(Device);
        LookFromAbove();
        spot.Draw(Frame, Vector3.Zero, new Vector2(40f, 20f), darkness: 0.8f, away: -Vector3.UnitZ);

        Image picture = Draw();

        float middle = picture.GetPixel(Middle, Middle).Red;
        float halfway = picture.GetPixel(Middle + 10, Middle).Red;
        Assert.Equal(0.1f, middle, 0.06f);
        Assert.InRange(halfway, middle + 0.05f, 0.45f);
        AssertColor(Gray, picture, Middle + 25, Middle);
        AssertColor(Gray, picture, Middle, Middle + 14);
    }

    [Fact]
    public void ASpotTurnsWithTheViewer()
    {
        SoftSpot spot = new(Device);
        LookFromAbove();
        spot.Draw(Frame, Vector3.Zero, new Vector2(40f, 20f), Red, away: Vector3.UnitX);

        Image picture = Draw();

        AssertColor(Gray, picture, Middle + 14, Middle);
        Assert.True(picture.GetPixel(Middle, Middle + 14).Red > 0.55f);
    }

    [Fact]
    public void ADarknessOfMoreThanEverythingIsAMistake()
    {
        SoftSpot spot = new(Device);

        Assert.Throws<ArgumentOutOfRangeException>(() => spot.Draw(Frame, Vector3.Zero, Vector2.One, darkness: 1.5f, away: Vector3.UnitX));
    }

    private void LookFromAbove()
    {
        Frame.Clear(Gray);
        Frame.UseCamera(new Camera
        {
            ViewHeight = Size, View = CameraView.Flat, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f),
        });
    }
}
