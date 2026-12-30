// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Bends pictures with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class BendDrawingTests : DrawingTest
{
    private const int ArtPixel = 4;

    private static readonly Bend Heat = new(BendShape.Heat, new Vector2(40f)) { Strength = 6f, WaveLength = 12f };
    private static readonly Bend Ring = new(BendShape.Ring, new Vector2(40f)) { Strength = 5f };

    /// <summary>Its red says the column and its green the row, so a pixel tells where it comes from.</summary>
    private readonly SpriteSheet places;

    /// <summary>The same for a picture with art of 16 by 16 pixels.</summary>
    private readonly SpriteSheet artPlaces;

    public BendDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        places = CreatePlaces(Size, pixelsPerUnit: 1f);
        artPlaces = CreatePlaces(Size / ArtPixel, pixelsPerUnit: 1f / ArtPixel);
    }

    public static TheoryData<BendShape, bool> ShapesAndEdges => new()
    {
        { BendShape.Heat, false }, { BendShape.Heat, true }, { BendShape.Ring, false }, { BendShape.Ring, true },
    };

    public override void Dispose()
    {
        artPlaces.Texture.Dispose();
        places.Texture.Dispose();
        base.Dispose();
    }

    [Theory]
    [MemberData(nameof(ShapesAndEdges))]
    public void ItMovesThePictureOnlyWhereItIs(BendShape shape, bool hasSmoothEdges)
    {
        Bend bend = (shape == BendShape.Ring ? Ring : Heat) with { Size = new Vector2(30f) };
        Frame.Draw(new Sprite(places));
        Image before = Draw(hasSmoothEdges);
        Frame.Draw(bend);

        Image after = Draw(hasSmoothEdges);

        int moved = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                bool isSame = before.GetPixel(x, y) == after.GetPixel(x, y);
                bool isInside = Math.Abs(x + 0.5f - Middle) <= 15f && Math.Abs(y + 0.5f - Middle) <= 15f;
                Assert.True(isSame || isInside, $"The pixel at ({x}, {y}) changed, but nothing bends it.");
                moved += isSame ? 0 : 1;
            }
        }

        Assert.True(moved > 100, $"Only {moved} pixels moved.");
    }

    [Fact]
    public void ARingShowsOnItsEdgeWhatIsNearerToTheCenter()
    {
        Frame.Draw(new Sprite(places));
        Frame.Draw(Ring);

        Image picture = Draw();

        // The strongest place is in the middle of the ring, which is 0.8 of the way from the center to the edge.
        AssertComesFrom(picture, Middle + 16, Middle, Middle + 11, Middle);
        AssertComesFrom(picture, Middle, Middle - 16, Middle, Middle - 11);
        AssertComesFrom(picture, Middle, Middle, Middle, Middle);
    }

    [Theory]
    [MemberData(nameof(ShapesAndEdges))]
    public void NothingFromBeyondTheEdgeIsShownAndNothingIsSmearedThere(BendShape shape, bool hasSmoothEdges)
    {
        // A strong one on each corner of the picture. Its edges must not come twice, as they would when a way ends at the edge.
        Frame.Clear(new Color(0f, 0f, 1f));
        Frame.Draw(new Sprite(places));

        foreach (Vector2 corner in new Vector2[] { new(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f) })
        {
            Bend bend = shape == BendShape.Ring ? Ring : Heat;
            Frame.Draw(bend with { Position = new Vector3(corner * Middle, 0f), Strength = 30f, RingWidth = 1f });
        }

        Image picture = Draw(hasSmoothEdges);

        for (int line = 0; line < Size; line++)
        {
            Assert.InRange(CountInRow(picture, line, color => color.Red < 0.5f / Size), 0, 2);
            Assert.InRange(CountInRow(picture, line, color => color.Red > 1f - (0.6f / Size)), 0, 2);
            Assert.Equal(0, CountInRow(picture, line, color => color.Blue > 0.02f));
        }
    }

    [Theory]
    [MemberData(nameof(ShapesAndEdges))]
    public void InPixelArtWholePixelsMove(BendShape shape, bool hasSmoothEdges)
    {
        Frame.Draw(new Sprite(artPlaces));
        Image before = Draw(hasSmoothEdges);
        Bend bend = shape == BendShape.Ring ? Ring : Heat;
        Frame.Draw(bend with { PixelSize = ArtPixel, Strength = 9f, Position = new Vector3(1.3f, -2.1f, 0f) });

        Image after = Draw(hasSmoothEdges);

        HashSet<Color> colorsBefore = [.. EveryPixel(before)];
        Assert.All(EveryPixel(after), color => Assert.Contains(color, colorsBefore));
        int moved = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Assert.Equal(after.GetPixel(x - (x % ArtPixel), y - (y % ArtPixel)), after.GetPixel(x, y));
                moved += before.GetPixel(x, y) == after.GetPixel(x, y) ? 0 : 1;
            }
        }

        Assert.True(moved >= 10 * ArtPixel * ArtPixel, $"Only {moved} pixels moved.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SolidThingsInFrontStayAsTheyAre(bool hasSmoothEdges)
    {
        StartFrame(CameraView.Perspective);
        Frame.Draw(new Sprite(places) { Position = new Vector3(0f, 0f, -60f), Size = new Vector2(300f) });
        Frame.Draw(Ring with { Position = new Vector3(0f, 0f, -20f), Size = new Vector2(80f), RingWidth = 1f });
        Image bent = Draw(hasSmoothEdges);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Tint = Orange });

        Image picture = Draw(hasSmoothEdges);

        // The box covers a bit more than 12 pixels. Its color must neither be bent nor show up around it.
        for (int x = 0; x < Size; x++)
        {
            int fromMiddle = Math.Abs((2 * x) + 1 - Size) / 2;

            if (fromMiddle < 5)
            {
                AssertColor(Orange, picture, x, Middle);
            }
            else if (fromMiddle > 7)
            {
                Assert.True(picture.GetPixel(x, Middle).Blue < 0.03f, $"The box shows up at {x}.");
            }
        }

        Assert.NotEqual(bent.GetPixel(Middle, Middle), picture.GetPixel(Middle, Middle));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItBendsItsLayerAndTheOnesBelow(bool hasSmoothEdges)
    {
        Frame.Draw(Ring with { Layer = 1 });
        DrawSprite(Color.White, new Vector3(11f, 0f, 0f), 4f);
        DrawSprite(Orange, new Vector3(-11f, 0f, 0f), 4f, layer: 1);
        DrawSprite(Red, new Vector3(0f, 11f, 0f), 4f, layer: 2);

        Image picture = Draw(hasSmoothEdges);

        // The first two are pulled outward, and the last one is not.
        Assert.True(picture.GetPixel(Middle + 15, Middle).Red > 0.9f);
        Assert.True(picture.GetPixel(Middle - 16, Middle).Red > 0.8f);
        AssertColor(Color.Black, picture, Middle, Middle - 16);
        AssertColor(Red, picture, Middle, Middle - 11);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void WhatShinesBendsWithTheWorld(bool hasSmoothEdges, bool isBright)
    {
        DrawSprite(CreateGray(0.7f), new Vector3(11f, 0f, 0f), 4f, new Glow(1f));
        Frame.Draw(Ring);
        Frame.UseEffects(new WorldEffects { LightColor = Color.Black });

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        AssertColor(CreateGray(0.7f), Draw(hasSmoothEdges), Middle + 15, Middle);
    }

    [Fact]
    public void NoStrengthChangesNothing()
    {
        Frame.Draw(new Sprite(places));
        byte[] before = Draw().Pixels.ToArray();
        Frame.Draw(Heat with { Strength = 0f });
        Frame.Draw(Ring with { Strength = 0f });
        Frame.Draw(Ring with { Size = Vector2.Zero });

        Assert.Equal(before, Draw().Pixels.ToArray());
    }

    [Fact]
    public void HeatMovesWithTheTime()
    {
        Frame.Draw(new Sprite(places));
        Frame.Draw(Heat);
        byte[] first = Draw().Pixels.ToArray();
        StartFrame();
        Frame.Draw(new Sprite(places));
        Frame.Draw(Heat with { Seconds = 0.2f });

        Assert.NotEqual(first, Draw().Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(hasSmoothEdges, DrawEverythingAtOnce);
    }

    [Fact]
    public void BendingMakesNoGarbage()
    {
        Frame.Draw(new Sprite(places));
        long without = MeasureGarbage();
        DrawEverythingAtOnce();

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void ABendAboveTheEffectsIsAnError()
    {
        Frame.Draw(Ring with { Layer = 5 });
        Frame.UseEffects(new WorldEffects { LastLayer = 4 });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong);
        Assert.Contains("layer 5", error.Message);
    }

    private static IEnumerable<Color> EveryPixel(Image picture)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                yield return picture.GetPixel(x, y);
            }
        }
    }

    private static int CountInRow(Image picture, int row, Func<Color, bool> isCounted)
    {
        int count = 0;

        for (int x = 0; x < picture.Width; x++)
        {
            count += isCounted(picture.GetPixel(x, row)) ? 1 : 0;
        }

        return count;
    }

    private static void AssertComesFrom(Image picture, int x, int y, int expectedX, int expectedY)
    {
        Color color = picture.GetPixel(x, y);
        Assert.Equal(expectedX, color.Red * (Size - 1), 1f);
        Assert.Equal(expectedY, color.Green * (Size - 1), 1f);
    }

    private SpriteSheet CreatePlaces(int size, float pixelsPerUnit)
    {
        Image image = new(size, size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                image.SetPixel(x, y, new Color(x / (size - 1f), y / (size - 1f), 0f));
            }
        }

        return new SpriteSheet(Device.CreateTexture(image, TextureFilter.Pixelated), pixelsPerUnit);
    }

    /// <summary>Has bends on two layers with bright light, blur, glow and a layer above the effects.</summary>
    private void DrawEverythingAtOnce()
    {
        Camera camera = new() { ViewHeight = Size, View = CameraView.Perspective };
        Frame.UseCamera(camera);
        Frame.Draw(new Sprite(places) { Position = new Vector3(0f, 0f, -90f), Size = new Vector2(200f) });
        Frame.Draw(new MeshInstance(Box, White.Texture) { OwnLight = 4f });
        DrawSprite(Orange, new Vector3(15f, 0f, 5f), 6f, new Glow(3f, 1f), layer: 1);
        DrawSprite(Orange, new Vector3(-15f, 0f, 5f), 6f, layer: 3);
        Frame.Draw(Ring);
        Frame.Draw(Heat with { Position = new Vector3(0f, 5f, -20f) });
        Frame.Draw(Heat with { Layer = 1 });
        Frame.UseEffects(new WorldEffects { LastLayer = 2 });
        Frame.UseBackgroundBlur(new BackgroundBlur { SharpUntil = 60f, Strength = 1f });
        Frame.UseBrightLight(new BrightLight());
    }
}
