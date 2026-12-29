// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Marks that lie on the ground or a wall, with the real graphics card.</summary>
/// <remarks>The camera looks down at a box. Its top is at a height of 0, and reaches 12 units to all sides.</remarks>
[Collection(GraphicsCard.CollectionName)]
public sealed class SurfaceMarkTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float HalfTop = 12f;

    private static readonly Color Green = new(0f, 1f, 0f);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMarkLiesOnTheGroundAndDoesNotHangOverItsEdge(bool isLit)
    {
        Camera camera = LookAt(new Vector3(0f, 40f, 30f));
        Image before = DrawGround();
        Frame.Draw(CreateMark(new Vector3(HalfTop, 0f, 0f)) with { IsLit = isLit });

        Image after = Draw();

        AssertChanges(before, after, camera, new Vector3(HalfTop - 2f, 0f, 0f), isChanged: true);
        AssertChanges(before, after, camera, new Vector3(HalfTop + 3f, 0f, 0f), isChanged: false);

        // The side of the box looks another way than the ground.
        AssertChanges(before, after, camera, new Vector3(0f, -4f, HalfTop), isChanged: false);
        AssertChanges(before, after, camera, new Vector3(-6f, 0f, 0f), isChanged: false);
    }

    [Fact]
    public void AMarkOnAWallLooksTheWayOfTheWall()
    {
        Camera camera = LookAt(new Vector3(0f, 30f, 40f));
        Image before = DrawGround();
        Frame.Draw(CreateMark(new Vector3(0f, -4f, HalfTop)) with { SurfaceDirection = Vector3.UnitZ });

        Image after = Draw();

        AssertChanges(before, after, camera, new Vector3(0f, -3f, HalfTop), isChanged: true);
        AssertChanges(before, after, camera, new Vector3(0f, 0f, HalfTop - 2f), isChanged: false);
    }

    /// <summary>A flat painting would lie inside a hill or above a hollow.</summary>
    [Fact]
    public void AMarkFollowsASlope()
    {
        Camera camera = LookAt(new Vector3(0f, 40f, 30f));
        const float Slope = 0.3f;
        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Slope);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Scale = new Vector3(2f, 0.1f, 2f), Rotation = turn, Tint = Gray });
        Image before = Draw();
        Frame.Draw(CreateMark(Vector3.Zero) with { SurfaceReach = 5f, Size = new Vector2(30f) });

        Image after = Draw();

        foreach (float side in (float[])[-4f, 4f])
        {
            AssertChanges(before, after, camera, Vector3.Transform(new Vector3(side, 0.6f, 0f), turn), isChanged: true);
        }
    }

    [Fact]
    public void WhatIsTooHighGetsNoMark()
    {
        LookAt(new Vector3(0f, 40f, 30f));
        Image before = DrawGround();
        Frame.Draw(CreateMark(new Vector3(0f, 3f, 0f)) with { SurfaceReach = 1f });

        Assert.Equal(before.Pixels.ToArray(), Draw().Pixels.ToArray());
    }

    /// <summary>The camera can stand in the middle of a large mark, or look away from it.</summary>
    [Fact]
    public void ACameraInsideOfAMarkSeesIt()
    {
        Camera camera = LookAt(new Vector3(0f, 3f, 6f));
        Image before = DrawGround();
        Frame.Draw(CreateMark(Vector3.Zero) with { Size = new Vector2(22f) });
        AssertChanges(before, Draw(), camera, Vector3.Zero, isChanged: true);

        Frame.Draw(CreateMark(new Vector3(0f, 0f, 500f)));
        Draw();
    }

    [Fact]
    public void AFlatWorldGetsAPlainPainting()
    {
        Painting mark = CreateMark(Vector3.Zero);
        Frame.Draw(mark);
        byte[] picture = Draw().Pixels.ToArray();
        StartFrame();
        Frame.Draw(mark with { SurfaceReach = 0f });

        Assert.Equal(Draw().Pixels.ToArray(), picture);
    }

    [Fact]
    public void ADirectionMustNotBeZero()
    {
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(CreateMark(Vector3.Zero) with { SurfaceDirection = Vector3.Zero }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(CreateMark(Vector3.Zero) with { SurfaceReach = -1f }));
    }

    private static Painting CreateMark(Vector3 position)
    {
        return new Painting(PaintingPattern.Glow, new Vector2(16f))
        {
            Position = position,
            SurfaceReach = 2f,
            Color = Green,
            HotColor = Green,
            Look = new PaintingLook(ColorSteps: 1, HasHardEdges: true),
        };
    }

    private static void AssertChanges(Image before, Image after, Camera camera, Vector3 place, bool isChanged)
    {
        Vector2 pixel = camera.WorldToScreen(place, new ScreenSize(Size, Size))!.Value;
        (int x, int y) = ((int)pixel.X, (int)pixel.Y);
        Assert.True(before.GetPixel(x, y) != after.GetPixel(x, y) == isChanged, $"The place {place} is wrong.");
    }

    private Camera LookAt(Vector3 eye)
    {
        StartFrame(CameraView.Perspective);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(eye, Vector3.Zero);
        Frame.UseCamera(camera);
        return camera;
    }

    private Image DrawGround()
    {
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, -HalfTop, 0f), Scale = new Vector3(2f), Tint = Gray });
        return Draw();
    }
}
