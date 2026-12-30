// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws clouds, glows, rings, stars and bands with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PaintingDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float PaintingSize = 40f;

    public static TheoryData<PaintingPattern, bool> PatternsAndEdges
    {
        get
        {
            TheoryData<PaintingPattern, bool> data = [];

            foreach (PaintingPattern pattern in Enum.GetValues<PaintingPattern>())
            {
                data.Add(pattern, false);
                data.Add(pattern, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(PatternsAndEdges))]
    public void APaintingStaysWithinItsSize(PaintingPattern pattern, bool hasSmoothEdges)
    {
        Image before = Draw(hasSmoothEdges);
        Frame.Draw(Create(pattern));

        Image after = Draw(hasSmoothEdges);

        int painted = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                bool isInside = MathF.Abs(x + 0.5f - Middle) <= PaintingSize / 2f && MathF.Abs(y + 0.5f - Middle) <= PaintingSize / 2f;
                bool isSame = before.GetPixel(x, y) == after.GetPixel(x, y);
                Assert.True(isSame || isInside, $"The pixel at ({x}, {y}) is painted, but it lies outside.");
                painted += isSame ? 0 : 1;
            }
        }

        Assert.True(painted > 60, $"Only {painted} pixels are painted.");
    }

    [Fact]
    public void AGlowIsBrightestInItsMiddle()
    {
        Frame.Draw(Create(PaintingPattern.Glow));

        Image picture = Draw();

        Assert.True(GetLight(picture, 0, 0) > GetLight(picture, 8, 0));
        Assert.True(GetLight(picture, 8, 0) > GetLight(picture, 15, 0));
    }

    [Fact]
    public void ARingIsEmptyInside()
    {
        Frame.Draw(Create(PaintingPattern.Ring) with { Detail = 0.3f });

        Image picture = Draw();

        Assert.Equal(GetLight(picture, 31, 31), GetLight(picture, 0, 0), 0.01f);
        Assert.True(GetLight(picture, 17, 0) > 0.2f);
    }

    [Fact]
    public void AStarHasRaysAndNothingBetweenThem()
    {
        Frame.Draw(Create(PaintingPattern.Star) with { Detail = 4f });

        Image picture = Draw();
        float[] around = [.. Enumerable.Range(0, 72).Select(step => step * MathF.Tau / 72f)
            .Select(angle => GetLight(picture, (int)MathF.Floor(MathF.Cos(angle) * 11f), (int)MathF.Floor(MathF.Sin(angle) * 11f)))];

        int rays = around.Where((light, index) => light > 0.1f && around[(index + 71) % 72] <= 0.1f).Count();
        Assert.Equal(4, rays);
    }

    /// <summary>Only a few pixels at an edge lie between two of the colors.</summary>
    [Fact]
    public void ACartoonCloudHasFewColors()
    {
        PaintingLook cartoon = new(ColorSteps: 3, HasHardEdges: true);
        Painting smoke = Create(PaintingPattern.Cloud) with { Heat = 0f, Color = Gray };
        Frame.Draw(smoke);
        int softColors = CountColors(Draw(), leastPixels: 1);
        StartFrame();
        Frame.Draw(smoke with { Look = cartoon });

        int cartoonColors = CountColors(Draw(), leastPixels: 40);

        // The background, and up to four colors.
        Assert.InRange(cartoonColors, 2, 5);
        Assert.True(softColors > 30, $"The soft cloud has only {softColors} colors.");
    }

    [Theory]
    [InlineData(PaintingPattern.Cloud, 0f)]
    [InlineData(PaintingPattern.Cloud, 0.8f)]
    [InlineData(PaintingPattern.Glow, 0f)]
    [InlineData(PaintingPattern.Ring, 1f)]
    [InlineData(PaintingPattern.Star, 0f)]
    [InlineData(PaintingPattern.Scorch, 0f)]
    [InlineData(PaintingPattern.Crack, 0.4f)]
    [InlineData(PaintingPattern.Hole, 0f)]
    [InlineData(PaintingPattern.Circle, 0f)]
    [InlineData(PaintingPattern.Slice, 0.9f)]
    [InlineData(PaintingPattern.Strip, 0.9f)]
    [InlineData(PaintingPattern.Lines, 0f)]
    public void PixelArtKeepsToWholePixels(PaintingPattern pattern, float rotation)
    {
        const int ArtPixel = 4;
        Frame.Draw(Create(pattern) with
        {
            Position = new Vector3(1.3f, -2.7f, 0f),
            Rotation = rotation,
            Look = new PaintingLook(ColorSteps: 3, HasHardEdges: true, PixelSize: ArtPixel),
        });

        Image picture = Draw();

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Assert.Equal(picture.GetPixel(x / ArtPixel * ArtPixel, y / ArtPixel * ArtPixel), picture.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void ACloudGetsHolesAsItWearsOff()
    {
        float[] light = [.. ((float[])[0f, 0.5f, 1f]).Select(wear =>
        {
            StartFrame();
            Frame.Draw(Create(PaintingPattern.Cloud) with { Wear = wear });
            return AddUpLight(Draw());
        })];

        Assert.True(light[0] > light[1]);
        Assert.True(light[1] > light[2]);
    }

    [Fact]
    public void WhatIsInFrontHidesIt()
    {
        StartFrame(CameraView.Perspective);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 0f, 60f), Vector3.Zero);
        Frame.UseCamera(camera);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, 20f) });
        Image before = Draw();
        Frame.Draw(Create(PaintingPattern.Glow));

        Image after = Draw();

        Assert.Equal(before.GetPixel(Middle, Middle), after.GetPixel(Middle, Middle));
        Assert.NotEqual(before.GetPixel(Middle + 20, Middle), after.GetPixel(Middle + 20, Middle));
    }

    /// <summary>Without softness, the ground cuts a cloud off in a straight line. With it, the cloud gets thinner toward the ground.</summary>
    [Fact]
    public void ACloudFadesWhereItMeetsSomethingSolid()
    {
        float hard = DrawAtTheWall(softness: 0f);
        float soft = DrawAtTheWall(softness: 12f);

        Assert.True(soft < hard * 0.7f, $"The cloud has {soft} light with softness and {hard} without.");
        Assert.True(soft > 0f);

        float DrawAtTheWall(float softness)
        {
            StartFrame(CameraView.Perspective);
            Camera camera = new() { View = CameraView.Perspective };
            camera.LookFrom(new Vector3(0f, 0f, 60f), Vector3.Zero);
            Frame.UseCamera(camera);
            Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, -8f), Tint = CreateGray(0.1f) });
            float without = GetLight(Draw(), 0, 0);
            Frame.Draw(Create(PaintingPattern.Glow) with { Color = Gray, HotColor = Gray, Softness = softness });
            return GetLight(Draw(), 0, 0) - without;
        }
    }

    /// <summary>In a band that is not solid, a place that is painted twice would be brighter, and a gap would be dark.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(80)]
    [InlineData(120)]
    [InlineData(-100)]
    public void ABandIsEvenInASharpTurn(int degrees)
    {
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        Vector3 turn = new(4f, 0f, 0f);
        Vector3 end = turn + (new Vector3(cosine, sine, 0f) * 24f);
        Color half = new(1f, 1f, 1f, 0.5f);
        Ribbon ribbon = new() { HotColor = half, Heat = 0f };
        Vector3[] way = [new Vector3(-24f, 0f, 0f), turn, end];
        Frame.Draw(ribbon, [.. way.Select(place => new RibbonPoint(place, 10f, half))]);

        Image picture = Draw();

        float usual = GetLight(picture, -10, 0);
        Assert.True(usual > 0.1f);

        for (float share = 0.1f; share < 0.95f; share += 0.02f)
        {
            Vector3 place = share < 0.5f ? Vector3.Lerp(way[0], turn, share * 2f) : Vector3.Lerp(turn, end, (share * 2f) - 1f);
            Assert.InRange(GetLight(picture, (int)MathF.Floor(place.X), (int)MathF.Floor(place.Y)), usual * 0.8f, usual * 1.12f);
        }
    }

    [Fact]
    public void PaintingsMakeNoGarbage()
    {
        long without = MeasureGarbage();

        foreach (PaintingPattern pattern in Enum.GetValues<PaintingPattern>())
        {
            Frame.Draw(Create(pattern) with { Halo = 0.5f, IsLit = true });
        }

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(Create(PaintingPattern.Glow) with { Size = new Vector2(-1f) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(Create(PaintingPattern.Glow) with { Heat = 1.1f }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(Create(PaintingPattern.Glow) with { Position = new Vector3(float.NaN) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(Create(PaintingPattern.Glow) with { Look = new PaintingLook(PixelSize: -1f) }));
    }

    private static Painting Create(PaintingPattern pattern)
    {
        return new Painting(pattern, new Vector2(PaintingSize)) { Heat = 1f, Detail = pattern is PaintingPattern.Star or PaintingPattern.Crack or PaintingPattern.Lines ? 5f : 0.5f };
    }

    /// <summary>Gives how bright a pixel is, counted from the middle of the picture to the right and up.</summary>
    private static float GetLight(Image picture, int x, int y)
    {
        Color pixel = picture.GetPixel(Middle + x, Middle - 1 - y);
        return (pixel.Red + pixel.Green + pixel.Blue) / 3f;
    }

    private static float AddUpLight(Image picture)
    {
        return Enumerable.Range(0, Size * Size).Sum(index => GetLight(picture, (index % Size) - Middle, (index / Size) - Middle));
    }

    private static int CountColors(Image picture, int leastPixels)
    {
        return Enumerable.Range(0, Size * Size)
            .GroupBy(index => picture.GetPixel(index % Size, index / Size))
            .Count(color => color.Count() >= leastPixels);
    }
}
