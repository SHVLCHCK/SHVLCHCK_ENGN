// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

public sealed class CameraTests
{
    private const float PixelTolerance = 0.01f;

    private static readonly ScreenSize Screen = new(1600, 800);

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void TheTargetIsInTheMiddle(CameraView view)
    {
        Camera camera = CreateTiltedCamera(view);

        AssertNear(new Vector2(800f, 400f), camera.WorldToScreen(camera.Target, Screen));
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void TheViewHeightReachesFromTheBottomToTheTop(CameraView view)
    {
        Camera camera = new() { View = view, ViewHeight = 8f };

        AssertNear(new Vector2(800f, 0f), camera.WorldToScreen(new Vector3(0f, 4f, 0f), Screen));
        AssertNear(new Vector2(800f, 800f), camera.WorldToScreen(new Vector3(0f, -4f, 0f), Screen));

        // The screen is twice as wide as high, so 8 units fit on each side of the middle.
        AssertNear(new Vector2(1600f, 400f), camera.WorldToScreen(new Vector3(8f, 0f, 0f), Screen));
        AssertNear(new Vector2(0f, 400f), camera.WorldToScreen(new Vector3(-8f, 0f, 0f), Screen));
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void ANarrowScreenShowsMoreHeightSoThatTheMinimumWidthFits(CameraView view)
    {
        Camera camera = new() { View = view, ViewHeight = 8f, MinimumViewWidth = 12f };
        ScreenSize narrow = new(600, 1200);

        AssertNear(new Vector2(0f, 600f), camera.WorldToScreen(new Vector3(-6f, 0f, 0f), narrow));
        AssertNear(new Vector2(600f, 600f), camera.WorldToScreen(new Vector3(6f, 0f, 0f), narrow));

        // Twice as high as wide, so 24 units fit from the bottom to the top.
        AssertNear(new Vector2(300f, 0f), camera.WorldToScreen(new Vector3(0f, 12f, 0f), narrow));

        Vector3 corner = camera.ScreenToWorld(Vector2.Zero, narrow)!.Value;
        Assert.InRange(Vector3.Distance(new Vector3(-6f, 12f, 0f), corner), 0f, 0.001f);
    }

    [Fact]
    public void TheDistanceIsStraightAlongTheView()
    {
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 0f, 10f), Vector3.Zero);

        Assert.Equal(10f, camera.GetDistance(Vector3.Zero, Screen), 0.001f);
        Assert.Equal(10f, camera.GetDistance(new Vector3(7f, 3f, 0f), Screen), 0.001f);
        Assert.Equal(-2f, camera.GetDistance(new Vector3(0f, 0f, 12f), Screen), 0.001f);

        camera.View = CameraView.Flat;
        Assert.Equal(3f, camera.GetDistance(new Vector3(1f, 1f, -3f), Screen), 0.001f);
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void AMinimumWidthThatFitsAnywayChangesNothing(CameraView view)
    {
        Camera usual = new() { View = view, ViewHeight = 8f };
        Camera withMinimum = new() { View = view, ViewHeight = 8f, MinimumViewWidth = 12f };
        Vector3 point = new(3f, 2f, -1f);

        Assert.Equal(usual.WorldToScreen(point, Screen), withMinimum.WorldToScreen(point, Screen));
    }

    [Fact]
    public void OnlyAPerspectiveViewShrinksFarThings()
    {
        Vector3 farPoint = new(4f, 0f, -20f);
        Vector3 nearPoint = new(4f, 0f, 4f);
        Camera flat = new();
        Camera perspective = new() { View = CameraView.Perspective };

        Assert.Equal(flat.WorldToScreen(farPoint, Screen), flat.WorldToScreen(nearPoint, Screen));
        Assert.True(perspective.WorldToScreen(farPoint, Screen)!.Value.X < flat.WorldToScreen(farPoint, Screen)!.Value.X);
        Assert.True(perspective.WorldToScreen(nearPoint, Screen)!.Value.X > flat.WorldToScreen(nearPoint, Screen)!.Value.X);
    }

    [Theory]
    [InlineData(CameraView.Flat, 0f)]
    [InlineData(CameraView.Flat, -3f)]
    [InlineData(CameraView.Perspective, 0f)]
    [InlineData(CameraView.Perspective, -3f)]
    public void AScreenPositionLeadsBackToTheSamePoint(CameraView view, float z)
    {
        Camera camera = CreateTiltedCamera(view);
        Vector3 point = new(1.5f, 2.5f, z);

        Vector2 screenPosition = camera.WorldToScreen(point, Screen)!.Value;
        Vector3 found = camera.ScreenToWorld(screenPosition, Screen, z)!.Value;

        Assert.InRange(Vector3.Distance(point, found), 0f, 0.001f);
        Assert.Equal(z, found.Z);
    }

    [Theory]
    [InlineData(CameraView.Flat, 0f)]
    [InlineData(CameraView.Flat, 1.25f)]
    [InlineData(CameraView.Perspective, 0f)]
    [InlineData(CameraView.Perspective, 1.25f)]
    public void AScreenPositionLeadsBackToTheSamePointOfTheGround(CameraView view, float height)
    {
        Camera camera = CreateTiltedCamera(view);
        Vector3 point = new(1.5f, height, -2.5f);

        Vector2 screenPosition = camera.WorldToScreen(point, Screen)!.Value;
        Vector3 found = camera.ScreenToGround(screenPosition, Screen, height)!.Value;

        Assert.InRange(Vector3.Distance(point, found), 0f, 0.001f);
        Assert.Equal(height, found.Y);
    }

    [Fact]
    public void ThereIsNoGroundAboveTheHorizon()
    {
        Camera level = new() { View = CameraView.Perspective };
        Vector2 above = new(Screen.Width / 2f, 0f);
        Vector2 below = new(Screen.Width / 2f, Screen.Height);

        Assert.Null(level.ScreenToGround(above, Screen, height: -1f));
        Assert.NotNull(level.ScreenToGround(below, Screen, height: -1f));
    }

    [Fact]
    public void AFlatCameraThatLooksStraightAheadSeesNoGround()
    {
        Assert.Null(new Camera().ScreenToGround(new Vector2(100f, 100f), Screen));
    }

    [Fact]
    public void PointsBehindAPerspectiveCameraAreNotOnTheScreen()
    {
        Camera camera = new() { View = CameraView.Perspective };

        Assert.Null(camera.WorldToScreen(new Vector3(0f, 0f, 1000f), Screen));
    }

    [Fact]
    public void NothingIsFoundWhereTheViewNeverReachesTheGivenZ()
    {
        // Looking along the X direction, every visible point has a different Z, and one row of pixels has only one.
        Camera sideways = new() { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f) };
        Camera perspective = new() { View = CameraView.Perspective };

        Assert.Null(sideways.ScreenToWorld(new Vector2(100f, 100f), Screen));
        Assert.Null(perspective.ScreenToWorld(new Vector2(100f, 100f), Screen, z: 1000f));
    }

    [Fact]
    public void AnEmptyScreenIsRejected()
    {
        Camera camera = new();

        Assert.Throws<ArgumentException>(() => camera.WorldToScreen(Vector3.Zero, new ScreenSize(0, 100)));
        Assert.Throws<ArgumentException>(() => camera.ScreenToWorld(Vector2.Zero, default));
        Assert.Throws<ArgumentException>(() => camera.ScreenToGround(Vector2.Zero, default));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void AnImpossibleViewHeightIsRejected(float height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera { ViewHeight = height });
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void AnImpossibleMinimumViewWidthIsRejected(float width)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera { MinimumViewWidth = width });
    }

    [Fact]
    public void TheMinimumViewWidthCanBeRemovedAgain()
    {
        Camera camera = new() { MinimumViewWidth = 12f };

        camera.MinimumViewWidth = null;

        Assert.Equal(
            new Camera().WorldToScreen(Vector3.One, new ScreenSize(100, 800)),
            camera.WorldToScreen(Vector3.One, new ScreenSize(100, 800)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(45f)]
    [InlineData(float.NaN)]
    public void AnImpossibleFieldOfViewIsRejected(float angle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera { FieldOfView = angle });
    }

    [Fact]
    public void OtherImpossibleValuesAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new Camera { Target = new Vector3(0f, float.NaN, 0f) });
        Assert.Throws<ArgumentException>(() => new Camera { Rotation = default });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera { View = (CameraView)7 });
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void TheViewSizeIsWhatFitsOnTheScreen(CameraView view)
    {
        Camera camera = new() { View = view, ViewHeight = 8f, MinimumViewWidth = 12f };

        Assert.Equal(new Vector2(16f, 8f), camera.GetViewSize(Screen));
        Assert.Equal(new Vector2(12f, 24f), camera.GetViewSize(new ScreenSize(600, 1200)));
        Assert.Throws<ArgumentException>(() => camera.GetViewSize(default));
    }

    /// <summary>The view is wished to be 640 by 360 pixels of the art. The last number is how much each of them is enlarged.</summary>
    [Theory]
    [InlineData(1280, 720, 2)]
    [InlineData(1920, 1080, 3)]
    [InlineData(2560, 1440, 4)]
    [InlineData(3840, 2160, 6)]
    [InlineData(1920, 1009, 3)]
    [InlineData(1366, 705, 2)]
    [InlineData(3440, 1440, 4)]
    [InlineData(1000, 1000, 1)]
    [InlineData(801, 603, 1)]
    [InlineData(320, 180, 1)]
    public void PixelArtIsEnlargedByAWholeNumberAndFillsTheScreen(int width, int height, int enlargement)
    {
        Camera camera = new() { ViewHeight = 11.25f, MinimumViewWidth = 20f };
        ScreenSize screen = new(width, height) { ArtPixelsPerUnit = 32 };

        Vector2 artPixels = camera.GetViewSize(screen) * 32f;

        AssertNear(new Vector2(width, height) / enlargement, artPixels);
    }

    [Fact]
    public void PixelArtMovesTheViewByAtMostHalfAPixel()
    {
        ScreenSize screen = new(1281, 719) { ArtPixelsPerUnit = 32 };

        for (int place = 0; place < 100; place++)
        {
            Camera camera = new() { Target = new Vector3(place * 0.0371f, place * -0.0293f, 0f), ViewHeight = 11.25f };
            Vector2 target = camera.WorldToScreen(camera.Target, screen)!.Value;
            Vector2 origin = camera.WorldToScreen(Vector3.Zero, screen)!.Value;

            Assert.InRange(target.X, 640f - PixelTolerance, 641f + PixelTolerance);
            Assert.InRange(target.Y, 359f - PixelTolerance, 360f + PixelTolerance);
            AssertNear(new Vector2(MathF.Round(origin.X), MathF.Round(origin.Y)), origin);
        }
    }

    /// <summary>Two points on the same line of sight are on the same pixel, wherever the camera is.</summary>
    [Fact]
    public void ACameraCanBePutSomewhereToLookAtAPoint()
    {
        Vector3 position = new(4f, 7f, 9f);
        Vector3 target = new(-2f, 1f, -5f);
        Camera camera = new() { View = CameraView.Perspective, FieldOfView = 1f };

        camera.LookFrom(position, target);

        Assert.Equal(target, camera.Target);
        AssertNear(new Vector2(800f, 400f), camera.WorldToScreen(Vector3.Lerp(position, target, 0.1f), Screen));
        AssertNear(new Vector2(800f, 400f), camera.WorldToScreen(Vector3.Lerp(position, target, 5f), Screen));

        // Behind the position there is nothing to see.
        Assert.Null(camera.WorldToScreen(Vector3.Lerp(position, target, -0.01f), Screen));
        Assert.Equal(Vector3.Distance(position, target), camera.ViewHeight / (2f * MathF.Tan(0.5f)), 0.001f);
    }

    [Fact]
    public void ACameraLooksStraightDownToo()
    {
        Camera camera = new() { View = CameraView.Perspective };

        camera.LookFrom(new Vector3(3f, 10f, 2f), new Vector3(3f, 0f, 2f));

        Vector2 farther = camera.WorldToScreen(new Vector3(3f, 0f, 1f), Screen)!.Value;
        Assert.Equal(800f, farther.X, 0.01f);
        Assert.True(farther.Y < 400f);
    }

    [Fact]
    public void ACameraCannotBeAtItsTarget()
    {
        Camera camera = new() { View = CameraView.Perspective };

        string message = Assert.Throws<ArgumentException>(() => camera.LookFrom(Vector3.One, Vector3.One)).Message;

        Assert.Contains("cannot be at its target", message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => camera.LookFrom(new Vector3(float.NaN), Vector3.One));
    }

    /// <summary>A person who is as wide as high in the world must be so on the picture too, wherever they stand.</summary>
    [Theory]
    [InlineData(CameraView.Flat, 0f)]
    [InlineData(CameraView.Flat, 50f)]
    [InlineData(CameraView.Perspective, 0f)]
    [InlineData(CameraView.Perspective, 38f)]
    [InlineData(CameraView.Perspective, 62f)]
    public void AStretchedSpriteHasItsRightShapeOnThePicture(CameraView view, float degreesDown)
    {
        const float Small = 0.001f;
        Camera camera = new()
        {
            View = view,
            ViewHeight = 10f,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -float.DegreesToRadians(degreesDown)),
        };

        foreach (Vector3 feet in new Vector3[] { new(0f, 0f, 0f), new(4f, 0f, -3f), new(-5f, 0f, 2f) })
        {
            float stretch = camera.GetUprightStretch(feet, Screen);
            Vector2 onPicture = camera.WorldToScreen(feet, Screen)!.Value;
            Vector2 top = camera.WorldToScreen(feet + new Vector3(0f, Small * stretch, 0f), Screen)!.Value;
            Vector2 right = camera.WorldToScreen(feet + new Vector3(Small, 0f, 0f), Screen)!.Value;

            Assert.Equal(right.X - onPicture.X, onPicture.Y - top.Y, 0.02f * (right.X - onPicture.X));
        }
    }

    [Fact]
    public void NothingIsStretchedForeverFromStraightAbove()
    {
        Camera camera = new() { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f) };

        Assert.Equal(4f, camera.GetUprightStretch(Vector3.Zero, Screen));
        Assert.Throws<ArgumentException>(() => camera.GetUprightStretch(new Vector3(float.NaN, 0f, 0f), Screen));
        Assert.Throws<ArgumentException>(() => camera.GetUprightStretch(Vector3.Zero, default));
    }

    private static Camera CreateTiltedCamera(CameraView view)
    {
        return new Camera
        {
            View = view,
            Target = new Vector3(1f, 2f, -1f),
            ViewHeight = 9f,
            Rotation = Quaternion.CreateFromYawPitchRoll(0.4f, -0.3f, 0.1f),
        };
    }

    private static void AssertNear(Vector2 expected, Vector2? actual)
    {
        Assert.NotNull(actual);
        Assert.InRange(Vector2.Distance(expected, actual.Value), 0f, PixelTolerance);
    }

    [Fact]
    public void ACameraForAMapShowsAllOfIt()
    {
        Camera camera = Camera.CreateForMap(columns: 10f, rows: 6f, tilesAround: 2f);

        Assert.Equal(new Vector3(5f, 3f, 0f), camera.Target);
        Assert.Equal((10f, 11f), (camera.ViewHeight, camera.MinimumViewWidth));
        Assert.Throws<ArgumentOutOfRangeException>(() => Camera.CreateForMap(columns: 0f, rows: 6f, tilesAround: 2f));
    }

    [Fact]
    public void ACameraFromADataFileLooksFromOnePlaceToTheOther()
    {
        StillCamera still = new()
        {
            From = new WorldPlace { X = 0f, Y = 3f, Z = 10f },
            To = new WorldPlace { X = 0f, Y = 3f, Z = 0f },
            DegreesOfView = 60f,
        };

        Camera camera = still.Create(moved: new Vector3(4f, 0f, 0f));

        Assert.Equal(new Vector3(4f, 3f, 0f), camera.Target);
        Assert.Equal(CameraView.Perspective, camera.View);
        Assert.Equal(MathF.PI / 3f, camera.FieldOfView, 0.0001f);
    }
}
