// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the shapes of things in one color, and edges around them, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class SilhouetteDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float HalfThing = 10f;
    private const float EdgeWidth = 3f;

    private static readonly Color Green = new(0f, 1f, 0f);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheInsideCoversTheWholeThingAndNothingElse(bool isMesh, bool hasSmoothEdges)
    {
        DrawThing(isMesh);
        DrawShape(isMesh, new Silhouette(Green));

        Image picture = Draw(hasSmoothEdges);

        AssertColors(picture, distance => distance < HalfThing ? Green : Color.Black, HalfThing);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheEdgeIsOnlyAroundTheThing(bool isMesh)
    {
        DrawShape(isMesh, new Silhouette(Green) { Part = SilhouettePart.Edge, Width = EdgeWidth });
        DrawThing(isMesh);

        Image picture = Draw();

        Color own = picture.GetPixel(Middle, Middle);
        Assert.NotEqual(Green, own);
        AssertColors(
            picture, distance => distance < HalfThing ? own : distance < HalfThing + EdgeWidth ? Green : Color.Black,
            HalfThing, HalfThing + EdgeWidth);
    }

    /// <summary>It would be lost far away.</summary>
    [Fact]
    public void AThinEdgeIsStillOnePixelWide()
    {
        DrawShape(isMesh: false, new Silhouette(Green) { Part = SilhouettePart.Edge, Width = 0.001f });

        Assert.Equal(Green, Draw().GetPixel(Middle + (int)HalfThing, Middle));
    }

    [Fact]
    public void ItHasTheSameColorAtNight()
    {
        Frame.UseEffects(new WorldEffects { LightColor = CreateGray(0.05f) });
        DrawThing(isMesh: false);
        DrawShape(isMesh: false, new Silhouette(Green));

        Assert.Equal(Green, Draw().GetPixel(Middle, Middle));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHiddenFigureShowsOnlyBehindTheWall(bool isMesh)
    {
        LookFromTheFront();

        // The wall is a box that covers the right half.
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(6f, 0f, 20f), Scale = new Vector3(1f, 4f, 0.1f), Tint = Red });
        Image wall = Draw();
        DrawShape(isMesh, new Silhouette(Green) { Part = SilhouettePart.HiddenInside, HiddenFrom = 4f });

        Image picture = Draw();

        Assert.Equal(Green, picture.GetPixel(Middle + 3, Middle));
        Assert.Equal(wall.GetPixel(Middle - 3, Middle), picture.GetPixel(Middle - 3, Middle));
    }

    /// <summary>Otherwise a figure would show through its own arm.</summary>
    [Fact]
    public void WhatIsNearItDoesNotHideIt()
    {
        LookFromTheFront();
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, 8f), Scale = new Vector3(1f, 1f, 0.1f), Tint = Red });
        Image before = Draw();
        DrawShape(isMesh: false, new Silhouette(Green) { Part = SilhouettePart.HiddenInside, HiddenFrom = 12f });

        Assert.Equal(before.Pixels.ToArray(), Draw().Pixels.ToArray());
    }

    [Fact]
    public void AThingWithoutAShapeIsDrawnAsBefore()
    {
        DrawThing(isMesh: true);
        DrawThing(isMesh: false);
        byte[] before = Draw().Pixels.ToArray();
        DrawShape(isMesh: true, new Silhouette(Green));
        Draw();
        StartFrame();
        DrawThing(isMesh: true);
        DrawThing(isMesh: false);

        Assert.Equal(before, Draw().Pixels.ToArray());
    }

    [Fact]
    public void ShapesMakeNoGarbage()
    {
        long without = MeasureGarbage();

        foreach (SilhouettePart part in Enum.GetValues<SilhouettePart>())
        {
            DrawShape(isMesh: true, new Silhouette(Green) { Part = part });
            DrawShape(isMesh: false, new Silhouette(Green) { Part = part });
        }

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WrongNumbersAndFreedTexturesAreFoundAtOnce()
    {
        Assert.ThrowsAny<ArgumentException>(() => DrawShape(isMesh: false, new Silhouette(Green) { Width = -1f }));
        Assert.ThrowsAny<ArgumentException>(() => DrawShape(isMesh: true, new Silhouette(Green) { HiddenFrom = float.NaN }));
        Assert.ThrowsAny<ArgumentException>(() => DrawShape(isMesh: true, new Silhouette(Green) { Part = (SilhouettePart)9 }));

        SpriteSheet freed = new(Device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White)), pixelsPerUnit: 1f);
        Frame.Draw(new Silhouette(Green), new Sprite(freed));
        freed.Texture.Dispose();
        Assert.Throws<ObjectDisposedException>(Frame.ThrowIfSomethingWasFreed);
        Assert.Throws<ObjectDisposedException>(() => Frame.Draw(new Silhouette(Green), new Sprite(freed)));
    }

    private static void AssertColors(Image picture, Func<float, Color> findColor, params float[] borders)
    {
        for (int x = 0; x < Middle; x++)
        {
            float distance = x + 0.5f;

            if (borders.All(border => MathF.Abs(border - distance) > 1f))
            {
                Assert.Equal(findColor(distance), picture.GetPixel(Middle + x, Middle));
                Assert.Equal(findColor(distance), picture.GetPixel(Middle, Middle + x));
            }
        }
    }

    private void LookFromTheFront()
    {
        StartFrame(CameraView.Perspective);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 0f, 60f), Vector3.Zero);
        Frame.UseCamera(camera);
    }

    private void DrawThing(bool isMesh)
    {
        if (isMesh)
        {
            Frame.Draw(CreateMesh());
        }
        else
        {
            Frame.Draw(CreateSprite());
        }
    }

    private void DrawShape(bool isMesh, in Silhouette shape)
    {
        if (isMesh)
        {
            Frame.Draw(shape, CreateMesh() with { Tint = Color.White });
        }
        else
        {
            Frame.Draw(shape, CreateSprite());
        }
    }

    private MeshInstance CreateMesh()
    {
        return new MeshInstance(Box, White.Texture) { Scale = new Vector3(HalfThing / 6f), Tint = Orange };
    }

    private Sprite CreateSprite()
    {
        return new Sprite(White) { Size = new Vector2(HalfThing * 2f), Tint = Orange };
    }
}
