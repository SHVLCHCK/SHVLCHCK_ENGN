// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws water, weather, slime and jelly in a flat view with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class FlatThingsDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int ArtPixel = 4;

    private static readonly PaintingLook Pixels = new(ColorSteps: 4, HasHardEdges: true, PixelSize: ArtPixel);

    /// <summary>Water that only mirrors, without anything that moves.</summary>
    private static readonly SideWaterLook PlainMirror = new()
    {
        Mirror = 1f, MirrorReach = 10_000f, RippleStrength = 0f, Bending = 0f, LineWidth = 0f, Foam = 0f, Tint = 0f, ClearDistance = 10_000f,
    };

    [Fact]
    public void WaterMirrorsWhatIsAboveItsLine()
    {
        Frame.Clear(Gray);
        DrawSprite(Red, new Vector3(0f, 10f, 0f), 6f);
        Frame.Draw(new SideWater(CreateLine(), PlainMirror));

        Image picture = Draw();

        AssertColor(Red, picture, Middle, Middle - 10);
        Assert.True(picture.GetPixel(Middle, Middle + 10).Red > 0.8f);
        Assert.InRange(picture.GetPixel(Middle, Middle + 20).Red, 0.35f, 0.5f);
        AssertColor(Gray, picture, Middle, Middle - 20);
    }

    [Fact]
    public void WaterColorsMoreOfWhatIsDeeper()
    {
        Frame.Clear(Color.White);
        SideWaterLook look = PlainMirror with { Mirror = 0f, DeepColor = Color.Black, ClearDistance = 10f };
        Frame.Draw(new SideWater(CreateLine(), look));

        Image picture = Draw();

        AssertColor(Color.White, picture, 5, Middle - 1);
        Assert.Equal(0.5f, picture.GetPixel(5, Middle + 10).Red, 0.03f);
        Assert.Equal(0.25f, picture.GetPixel(5, Middle + 20).Red, 0.03f);
    }

    [Fact]
    public void WaterEndsAtItsSidesAndItsBottom()
    {
        Frame.Clear(Gray);
        WaterLine line = new(-10f, 10f, 0f);
        Frame.Draw(new SideWater(line, new SideWaterLook()) { Bottom = -12f });

        Image picture = Draw();

        AssertColor(Gray, picture, Middle - 11, Middle + 5);
        AssertColor(Gray, picture, Middle + 10, Middle + 5);
        AssertColor(Gray, picture, Middle, Middle + 12);
        Assert.NotEqual(picture.GetPixel(Middle - 11, Middle + 5), picture.GetPixel(Middle, Middle + 5));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InPixelArtNothingLiesBetweenTwoPixels(bool isBright)
    {
        WaterLine line = CreateLine();
        line.WaveHeight = 6f;
        line.Splash(4f, 8f, 60f);
        FlatWeather weather = CreateWeather(FallingKind.Snow);
        Run(line, weather, 40);

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight { SunBrightness = 0f });
        }

        // The art below is made of whole pixels too, so every block of four by four must have one color.
        Frame.Clear(Gray);
        DrawSprite(Orange, new Vector3(-10f, 14f, 0f), 12f);
        DrawSprite(Red, new Vector3(10f, -14f, 0f), 12f);
        weather.Weather.SnowCover = 1f;
        weather.SnowDepth = 6f;
        weather.Fog = 0.8f;
        weather.FogLumpSize = 20f;
        weather.Draw(Frame);
        Frame.Draw(CreateSlime(Pixels), [new SlimeDrop(new Vector2(-14f, 12f), 6.3f), new SlimeDrop(new Vector2(-5f, 15f), 4.1f)]);
        Frame.Draw(new SideWater(line, new SideWaterLook { Look = Pixels, RippleSize = 9f, Beams = 1f, LightPatterns = 1f, FlowSpeed = 3f }));

        Image picture = Draw();

        AssertHasWholePixels(picture);
    }

    [Fact]
    public void TheThreeStylesLookDifferent()
    {
        Image[] pictures = [.. new PaintingLook[] { default, new(3, true), Pixels }.Select(DrawSlimeAlone)];

        Assert.True(CountColors(pictures[0]) > CountColors(pictures[2]) * 2, "The slime in pixel art has almost as many colors as the smooth one.");
        Assert.True(CountChanged(pictures[0], pictures[1]) > 100, "The drawn slime looks like the smooth one.");
        Assert.True(CountChanged(pictures[1], pictures[2]) > 100, "The slime in pixel art looks like the drawn one.");
    }

    [Fact]
    public void ADropAloneIsAsLargeAsItsRadiusAndTwoFlowTogether()
    {
        Slime slime = CreateSlime(default) with { EdgeWidth = 0f, Shine = 0f, Color = Red };
        Frame.Draw(slime, [new SlimeDrop(Vector2.Zero, 10f)]);
        Image alone = Draw();
        StartFrame();
        Frame.Draw(slime, [new SlimeDrop(new Vector2(-11.5f, 0f), 10f), new SlimeDrop(new Vector2(11.5f, 0f), 10f)]);
        Image together = Draw();

        Assert.True(alone.GetPixel(Middle + 9, Middle).Red > 0f);
        Assert.Equal(0f, alone.GetPixel(Middle + 10, Middle).Red);
        Assert.True(together.GetPixel(Middle, Middle).Red > 0f);
        Assert.Equal(0f, together.GetPixel(Middle, Middle + 9).Red);
    }

    [Fact]
    public void HotSlimeShinesInADarkWorld()
    {
        WorldEffects dark = new() { LightColor = Color.Black };
        Slime slime = CreateSlime(default) with { Heat = 1f, Halo = 1f, ShineColor = Orange };
        Frame.UseEffects(dark);
        Frame.Draw(slime with { Heat = 0f }, [new SlimeDrop(Vector2.Zero, 12f)]);
        Image cold = Draw();
        StartFrame();
        Frame.UseEffects(dark);
        Frame.Draw(slime, [new SlimeDrop(Vector2.Zero, 12f)]);
        Image hot = Draw();

        AssertPlain(Color.Black, cold);
        Assert.True(Enumerable.Range(-8, 16).Max(x => hot.GetPixel(Middle + x, Middle).Red) > 0.4f);
        Assert.True(hot.GetPixel(Middle + 14, Middle).Red > 0f, "It has no soft light around it.");
    }

    [Theory]
    [InlineData(TextureFilter.Pixelated)]
    [InlineData(TextureFilter.Smooth)]
    public void AtRestJellyLooksLikeItsSprite(TextureFilter filter)
    {
        using Texture texture = Device.CreateTexture(CreateArt(), filter);
        Sprite sprite = new(new SpriteSheet(texture, 0.25f)) { Position = new Vector3(2f, 4f, 0f), Tint = Orange };
        Frame.Draw(sprite);
        Image expected = Draw();
        StartFrame();
        Frame.Draw(new Jelly(sprite, new JellyWobble()));

        AssertAlike(expected, Draw(), mostDifference: 1);
    }

    [Fact]
    public void WobblingJellyKeepsItsFootAndItsWholePixels()
    {
        using Texture texture = Device.CreateTexture(CreateArt(), TextureFilter.Pixelated);
        JellyWobble wobble = new();
        wobble.Land(5f);
        wobble.Push(3f);
        float stretch = 0f;

        for (int step = 0; step < 6; step++)
        {
            wobble.Step(1f / 60f);
            stretch = wobble.Stretch;
        }

        Frame.Draw(new Jelly(new Sprite(new SpriteSheet(texture, 0.25f)), wobble));
        Image picture = Draw();

        AssertHasWholePixels(picture);
        Assert.True(stretch < -0.1f);
        Assert.NotEqual(Color.Black, picture.GetPixel(Middle, Middle + 15));
        AssertColor(Color.Black, picture, Middle, Middle + 16);
        AssertColor(Color.Black, picture, Middle, Middle - 15);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EverythingCanBeDrawnTogetherWithoutGarbage(bool isBright)
    {
        using Texture texture = Device.CreateTexture(CreateArt(), TextureFilter.Pixelated);
        WaterLine line = CreateLine();
        FlatWeather weather = CreateWeather(FallingKind.Rain);
        Run(line, weather, 30);
        line.Splash(0f, 5f, 40f);
        weather.Fog = 0.5f;
        weather.Weather.SnowCover = 0.5f;
        long without = MeasureGarbage();
        DrawEverything(line, weather, texture, isBright);

        Assert.Equal(without, MeasureGarbage());
        long before = 0;

        for (int count = 0; count < 5; count++)
        {
            before = GC.GetAllocatedBytesForCurrentThread();
            DrawEverything(line, weather, texture, isBright);
            before = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        // The camera and what a game sets for the whole picture are made new by the test itself.
        Assert.InRange(before, 0, 2_000);
    }

    [Fact]
    public void ThePictureCanChangeItsSize()
    {
        WaterLine line = CreateLine();
        FlatWeather weather = CreateWeather(FallingKind.Rain);
        Run(line, weather, 30);

        AssertThePictureCanChangeItsSize(hasSmoothEdges: true, () =>
        {
            Frame.UseCamera(new Camera { ViewHeight = Size });
            DrawSprite(Orange, new Vector3(5f, 8f, 0f), 10f);
            weather.Draw(Frame);
            Frame.Draw(new SideWater(line, new SideWaterLook()));
        });
    }

    [Fact]
    public void ACameraWithDepthIsExplained()
    {
        StartFrame(CameraView.Perspective);
        using Texture texture = Device.CreateTexture(CreateArt(), TextureFilter.Pixelated);
        FlatWeather weather = CreateWeather(FallingKind.Rain);

        AssertIsExplained("Water or Sea", () => Frame.Draw(new SideWater(CreateLine(), new SideWaterLook())));
        AssertIsExplained("UseGroundFog", () => Frame.Draw(new FogBank(new Vector4(0f, 0f, 1f, 1f), Gray)));
        AssertIsExplained("Material", () => Frame.Draw(new Slime(Red), [default]));
        AssertIsExplained("Size", () => Frame.Draw(new Jelly(new Sprite(White), new JellyWobble())));
        AssertIsExplained("UseWeather", () => weather.Draw(Frame));
    }

    [Fact]
    public void WaterAboveTheEffectsIsExplained()
    {
        Frame.UseEffects(new WorldEffects { LastLayer = 0 });
        Frame.Draw(new SideWater(CreateLine(), new SideWaterLook()) { Layer = 3 });

        Assert.Contains("layer 3", Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImpossibleThingsAreExplained()
    {
        Assert.Contains("48", Assert.Throws<ArgumentException>(() => Frame.Draw(new Slime(Red), new SlimeDrop[49])).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => Frame.Draw(new SideWater(null!, new SideWaterLook())));
        Assert.Throws<ArgumentOutOfRangeException>(() => Frame.Draw(new SideWater(CreateLine(), new SideWaterLook { Mirror = 2f })));
        Assert.Throws<ArgumentException>(() => Frame.Draw(new Jelly(new Sprite(White) { Rotation = 1f }, new JellyWobble())));
    }

    private static void AssertIsExplained(string advice, Action draw)
    {
        string message = Assert.Throws<InvalidOperationException>(draw).Message;
        Assert.Contains("UseCamera", message, StringComparison.Ordinal);
        Assert.Contains(advice, message, StringComparison.Ordinal);
    }

    private static WaterLine CreateLine()
    {
        return new WaterLine(-100f, 100f, 0f, spacing: 1f) { Gravity = 60f, RunSpeed = 30f, HighestWave = 8f, HighestSplash = 20f, SplashHeight = 1f };
    }

    private static FlatWeather CreateWeather(FallingKind kind)
    {
        FlatWeather weather = new(new Weather { Kind = kind, Amount = 0.05f, Size = 20f, FallSpeed = 6f, Wind = new Wind { Speed = 6f } }) { Look = Pixels };
        weather.SetLedges([new Ledge(-24f, -8f, 8f)]);
        return weather;
    }

    private static Slime CreateSlime(PaintingLook look)
    {
        return new Slime(new Color(0.3f, 0.8f, 0.3f, 0.8f)) { EdgeWidth = 1f, Look = look };
    }

    private static void Run(WaterLine line, FlatWeather weather, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            weather.Weather.Wind!.Step(1f / 60f);
            weather.Weather.Step(1f / 60f);
            weather.Step(1f / 60f, Vector2.Zero, new Vector2(Size));
            line.Step(1f / 60f);
        }
    }

    /// <summary>Makes a picture of 8 by 8 pixels in which each one has another color than its neighbors.</summary>
    private static Image CreateArt()
    {
        Image image = new(8, 8);

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                image.SetPixel(x, y, new Color((x + 1) / 8f, (y + 1) / 8f, (x + y) % 2));
            }
        }

        return image;
    }

    private static void AssertHasWholePixels(Image picture)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                Color expected = picture.GetPixel(x / ArtPixel * ArtPixel, y / ArtPixel * ArtPixel);
                Assert.True(expected == picture.GetPixel(x, y), $"The pixel of the art at ({x}, {y}) has two colors.");
            }
        }
    }

    private static int CountColors(Image picture)
    {
        HashSet<Color> colors = [];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                colors.Add(picture.GetPixel(x, y));
            }
        }

        return colors.Count;
    }

    private static int CountChanged(Image first, Image second)
    {
        return Enumerable.Range(0, Size * Size).Count(index => first.GetPixel(index % Size, index / Size) != second.GetPixel(index % Size, index / Size));
    }

    private Image DrawSlimeAlone(PaintingLook look)
    {
        StartFrame();
        Frame.Draw(CreateSlime(look), [new SlimeDrop(new Vector2(-6f, 0f), 12f), new SlimeDrop(new Vector2(10f, 3f), 9f)]);
        return Draw();
    }

    private void DrawEverything(WaterLine line, FlatWeather weather, Texture texture, bool isBright)
    {
        StartFrame();
        Frame.UseEffects(new WorldEffects { LastLayer = 2 });

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight { SunBrightness = 0f });
        }

        DrawSprite(Orange, new Vector3(5f, 8f, 0f), 10f, new Glow(1f, 1f));
        weather.Draw(Frame);
        Frame.Draw(CreateSlime(Pixels) with { Heat = 0.5f, Halo = 1f }, [new SlimeDrop(new Vector2(-14f, 12f), 6f)]);
        Frame.Draw(new Jelly(new Sprite(new SpriteSheet(texture, 0.5f)) { Glow = new Glow(1f, 0.5f) }, new JellyWobble()));
        Frame.Draw(new SideWater(line, new SideWaterLook()) { Layer = 1 });
        Frame.Draw(new Bend(BendShape.Heat, new Vector2(20f)) { Layer = 1 });
        DrawSprite(Red, new Vector3(-5f, -8f, 0f), 6f, new Glow(1f, 1f), layer: 1);
    }
}
