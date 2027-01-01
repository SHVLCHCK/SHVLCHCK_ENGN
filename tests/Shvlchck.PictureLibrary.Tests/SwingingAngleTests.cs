// 270101_code
// 270101_documentation
using Shvlchck.PixelArt;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class SwingingAngleTests
{
    private const float Seconds = 1f / 30f;

    [Fact]
    public void ItStaysWhereItIsWantedUntilSomethingPushesIt()
    {
        SwingingAngle swinging = new(swingsPerSecond: 2f, damping: 0.3f, angle: 40f);
        swinging.Move(40f, Seconds);
        Assert.Equal(40f, swinging.Angle);

        swinging.Push(90f);
        swinging.Move(40f, Seconds);
        Assert.True(swinging.Angle > 40f);
    }

    [Fact]
    public void ItSwingsPastTheWantedAngleAndComesToRestThere()
    {
        SwingingAngle swinging = new(swingsPerSecond: 2f, damping: 0.3f, angle: 0f);
        List<float> angles = [];

        for (int picture = 0; picture < 150; picture++)
        {
            swinging.Move(30f, Seconds);
            angles.Add(swinging.Angle);
        }

        Assert.True(angles.Max() > 31f);
        Assert.Equal(30f, angles[^1], tolerance: 0.1f);
    }

    [Fact]
    public void AMirroredOneSwingsOnTheOtherSideInTheSameWay()
    {
        SwingingAngle usual = new(swingsPerSecond: 2f, damping: 0.3f, angle: 20f);
        SwingingAngle mirrored = new(swingsPerSecond: 2f, damping: 0.3f, angle: 20f);
        usual.Push(50f);
        mirrored.Push(50f);
        mirrored.Mirror();

        for (int picture = 0; picture < 10; picture++)
        {
            usual.Move(35f, Seconds);
            mirrored.Move(180f - 35f, Seconds);
            Assert.Equal(180f - usual.Angle, mirrored.Angle, tolerance: 0.01f);
        }
    }
}
