// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>What the whole picture does when something heavy hits, and the band behind a swing, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class HardHitDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ThePictureGetsOnlyBlackAndWhite(bool isSwapped, bool hasBrightLight)
    {
        DrawHalves();
        Frame.UseEffects(new WorldEffects { BlackAndWhite = 1f, IsBlackAndWhiteSwapped = isSwapped });

        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        Image picture = Draw();

        Assert.Equal(isSwapped ? Color.Black : Color.White, picture.GetPixel(10, Middle));
        Assert.Equal(isSwapped ? Color.White : Color.Black, picture.GetPixel(Size - 10, Middle));
    }

    [Fact]
    public void WithoutBlackAndWhiteTheOtherWayRoundChangesNothing()
    {
        DrawHalves();
        Frame.UseEffects(new WorldEffects { Mood = new ColorMood { Contrast = 1.1f } });
        byte[] usual = Draw().Pixels.ToArray();
        Frame.UseEffects(new WorldEffects { Mood = new ColorMood { Contrast = 1.1f }, IsBlackAndWhiteSwapped = true });

        Assert.Equal(usual, Draw().Pixels.ToArray());
        Assert.ThrowsAny<ArgumentException>(() => new WorldEffects { BlackAndWhite = 1.1f });
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void AZoomKeepsOnePlaceWhereItIs(CameraView view)
    {
        StartFrame(view);
        Vector3 toward = new(12f, -8f, 0f);
        Vector2 before = Find(toward);
        Vector2 middle = Find(Vector3.Zero);
        Frame.ZoomView(1.25f, toward);

        Assert.Equal(before.X, Find(toward).X, 0.01f);
        Assert.Equal(before.Y, Find(toward).Y, 0.01f);
        Assert.Equal((middle - before).Length() * 1.25f, (Find(Vector3.Zero) - before).Length(), 0.02f);

        StartFrame(view);
        Assert.Equal(middle, Find(Vector3.Zero));

        Vector2 Find(Vector3 place)
        {
            return Frame.CameraPose.FindOnPicture(place, new ScreenSize(Size, Size))!.Value;
        }
    }

    [Fact]
    public void AZoomLeavesPixelArtAlone()
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size) { ArtPixelsPerUnit = 1 });
        Frame.UseCamera(new Camera { ViewHeight = Size });
        float height = Frame.CameraPose.ViewHeight;

        Frame.ZoomView(1.3f, Vector3.One);

        Assert.Equal(height, Frame.CameraPose.ViewHeight);
        Assert.ThrowsAny<ArgumentException>(() => Frame.ZoomView(0f, Vector3.Zero));
    }

    [Theory]
    [InlineData(CameraView.Flat)]
    [InlineData(CameraView.Perspective)]
    public void APlaceOfTheWorldIsFoundOnThePicture(CameraView view)
    {
        StartFrame(view);
        Camera camera = new() { ViewHeight = Size, View = view };
        Vector3 place = new(7f, 5f, 0f);

        Assert.Equal(camera.WorldToScreen(place, new ScreenSize(Size, Size)), Frame.FindOnScreen(place));
        Vector2 step = Frame.FindOnScreen(Vector3.UnitX)!.Value - Frame.FindOnScreen(Vector3.Zero)!.Value;
        Assert.Equal(step.X, Frame.FindPixelsPerUnit(Vector3.Zero), 0.01f);
    }

    [Fact]
    public void WhatIsBehindTheCameraIsNotOnThePicture()
    {
        StartFrame(CameraView.Perspective);

        Assert.Null(Frame.FindOnScreen(new Vector3(0f, 0f, 10000f)));
    }

    /// <summary>The band is bright at the tip, and there is nothing beyond it.</summary>
    [Theory]
    [InlineData(0f, false)]
    [InlineData(0f, true)]
    [InlineData(4f, true)]
    public void TheBandBehindASwingIsBrightAtItsTip(float pixelSize, bool hasHardEdges)
    {
        const float Tip = 26f;
        Frame.Draw(
            new Ribbon { HotColor = Color.White, Heat = 1f, Look = new PaintingLook(hasHardEdges ? 3 : 0, hasHardEdges, PixelSize: pixelSize) },
            CreateSwing(handle: 10f, Tip));

        Image picture = Draw();

        Assert.True(GetLight(picture, Tip - 3f) > 0.85f);
        Assert.True(GetLight(picture, Tip - 3f) > GetLight(picture, 16f));
        Assert.Equal(0f, GetLight(picture, Tip + 4f));
        Assert.Equal(0f, GetLight(picture, 5f));

        for (int index = 0; pixelSize > 0f && index < Size * Size; index++)
        {
            (int x, int y) = (index % Size, index / Size);
            Assert.Equal(picture.GetPixel(x / 4 * 4, y / 4 * 4), picture.GetPixel(x, y));
        }
    }

    /// <summary>In a world with depth, the ground would otherwise cover the lines that run toward the camera.</summary>
    [Fact]
    public void SpeedLinesAreInFrontOfEverything()
    {
        DrawWall();
        Image without = Draw();
        DrawWall();
        Frame.Draw(new Painting(PaintingPattern.Lines, new Vector2(Size)) { Position = new Vector3(0f, 0f, -20f), Color = Color.White, Detail = 24f });

        Assert.NotEqual(without.Pixels.ToArray(), Draw().Pixels.ToArray());

        void DrawWall()
        {
            StartFrame(CameraView.Perspective);
            Frame.Draw(new MeshInstance(Box, White.Texture) { Scale = new Vector3(20f, 20f, 1f), Tint = new Color(0.1f, 0.1f, 0.1f) });
        }
    }

    [Fact]
    public void ABandNeedsTwoDifferentPlaces()
    {
        RibbonEdge edge = new(Vector3.Zero, Vector3.UnitX, Color.White);
        Frame.Draw(new Ribbon(), (ReadOnlySpan<RibbonEdge>)[]);
        Frame.Draw(new Ribbon(), (ReadOnlySpan<RibbonEdge>)[edge]);
        Frame.Draw(new Ribbon(), (ReadOnlySpan<RibbonEdge>)[edge, edge]);

        Assert.True(Frame.DrawList.Paintings.IsEmpty);
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(new Ribbon(), [edge, edge with { Outer = new Vector3(float.NaN) }]));
    }

    private static RibbonEdge[] CreateSwing(float handle, float tip)
    {
        return [.. Enumerable.Range(0, 25).Select(index => MathF.PI * index / 24f)
            .Select(angle => new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0f))
            .Select(way => new RibbonEdge(way * handle, way * tip, Orange))];
    }

    /// <summary>Gives how bright the picture is straight above its middle.</summary>
    private static float GetLight(Image picture, float height)
    {
        Color pixel = picture.GetPixel(Middle, Middle - 1 - (int)height);
        return (pixel.Red + pixel.Green + pixel.Blue) / 3f;
    }

    private void DrawHalves()
    {
        DrawSprite(new Color(0.8f, 0.5f, 0.3f), new Vector3(-Middle, 0f, 0f), Size);
        DrawSprite(new Color(0.1f, 0.2f, 0.3f), new Vector3(Middle, 0f, 0f), Size);
    }
}
