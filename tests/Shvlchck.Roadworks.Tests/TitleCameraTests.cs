// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Cameras;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests;

public sealed class TitleCameraTests
{
    private static readonly TitleCameraSettings Settings = TestFiles.Game.Cameras.Title;

    [Fact]
    public void TheCarStandsOnTheRightAndTheCameraNeverJumps()
    {
        TitleCamera title = new();
        Vector3 car = new(10f, 2f, -5f);
        Vector3 before = GetRight(title.GetCamera(Settings, car, -Vector3.UnitZ, blend: 1f));

        for (int step = 0; step < 60 * (int)Settings.SwaySeconds; step++)
        {
            title.Step(1f / 60f);
            Camera camera = title.GetCamera(Settings, car, -Vector3.UnitZ, blend: 1f);
            Vector3 right = GetRight(camera);

            // What the camera looks at is to the left of the car, so the car is right of the middle of the picture.
            Assert.Equal(Settings.LookBeside, Vector3.Dot(car - camera.Target, right), 0.2f);
            Assert.True(Vector3.Distance(before, right) < 0.01f);
            before = right;
        }
    }

    private static Vector3 GetRight(Camera camera)
    {
        return Vector3.Transform(Vector3.UnitX, camera.Rotation);
    }
}
