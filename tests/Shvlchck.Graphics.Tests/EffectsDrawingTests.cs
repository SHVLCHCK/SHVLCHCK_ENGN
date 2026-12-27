// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws worlds with light, glow and moods with the real graphics card, and looks at single pixels.</summary>
/// <remarks>One unit of the world is one pixel, and 0,0 is the middle of the picture.</remarks>
[Collection(GraphicsCard.CollectionName)]
public sealed class EffectsDrawingTests : IDisposable
{
    private const int Size = 64;
    private const int Middle = Size / 2;

    private static readonly Color Gray = new(0.5f, 0.5f, 0.5f);
    private static readonly Color Red = new(1f, 0f, 0f);
    private static readonly Color Orange = new(0.9f, 0.6f, 0.2f);
    private static readonly Color Night = new(0.2f, 0.25f, 0.5f);

    private readonly GraphicsDevice device;
    private readonly StringWriter warnings = new();
    private readonly ImageRenderer renderer;
    private readonly ImageRenderer smooth;
    private readonly Frame frame;
    private readonly SpriteSheet white;
    private readonly SpriteSheet varied;
    private readonly Mesh box;
    private readonly WorldEffects effects = new();

    public EffectsDrawingTests(GraphicsCard graphicsCard)
    {
        device = graphicsCard.Device;
        renderer = new ImageRenderer(device, new ScreenSize(Size, Size));
        smooth = new ImageRenderer(device, new ScreenSize(Size, Size), new EdgeSmoothing(isWanted: true, warnings));
        frame = new Frame(device);
        white = new SpriteSheet(device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White)), pixelsPerUnit: 1f);
        varied = new SpriteSheet(
            device.CreateTexture(TestImages.CreateVaried(Size, Size), TextureFilter.Pixelated), pixelsPerUnit: 1f);
        box = device.CreateMesh(MeshData.CreateBox(new Vector3(12f)));
        StartFrame();
    }

    public void Dispose()
    {
        box.Dispose();
        varied.Texture.Dispose();
        white.Texture.Dispose();
        smooth.Dispose();
        renderer.Dispose();
    }

    [Theory]
    [InlineData(CameraView.Flat, false)]
    [InlineData(CameraView.Flat, true)]
    [InlineData(CameraView.Perspective, false)]
    [InlineData(CameraView.Perspective, true)]
    public void EffectsThatChangeNothingGiveExactlyTheSamePicture(CameraView view, bool hasSmoothEdges)
    {
        ImageRenderer drawing = hasSmoothEdges ? smooth : renderer;
        DrawMixedWorld(view);
        byte[] without = drawing.Draw(frame).Pixels.ToArray();

        frame.UseEffects(effects);

        Assert.Equal(without, drawing.Draw(frame).Pixels.ToArray());
    }

    [Fact]
    public void EveryStepOfAColorStaysTheSame()
    {
        // 256 grays in a row of 4 by 64 pixels, so that no step gets lost on the way to the linear scale and back.
        Image steps = new(4, Size);

        for (int step = 0; step < 256; step++)
        {
            float value = step / 255f;
            steps.SetPixel(step % 4, step / 4, new Color(value, 1f - value, value));
        }

        using Texture texture = device.CreateTexture(steps, TextureFilter.Pixelated);
        frame.Draw(new Sprite(new SpriteSheet(texture, pixelsPerUnit: 1f)));
        byte[] without = renderer.Draw(frame).Pixels.ToArray();

        frame.UseEffects(effects);

        Assert.Equal(without, renderer.Draw(frame).Pixels.ToArray());
    }

    [Fact]
    public void SomethingWhiteHasTheColorOfTheLight()
    {
        FillWith(Color.White);
        effects.LightColor = Night;
        frame.UseEffects(effects);

        AssertPlain(Night, renderer.Draw(frame));
    }

    [Fact]
    public void LampsAddUpLikeRealLight()
    {
        const float FirstShare = 0.4f;
        const float SecondShare = 0.25f;
        FillWith(Gray);
        effects.LightColor = Color.Black;

        Color first = DrawWithLamps(CreateLamp(FirstShare));
        Color second = DrawWithLamps(CreateLamp(SecondShare));
        Color both = DrawWithLamps(CreateLamp(FirstShare), CreateLamp(SecondShare));

        float full = ToLinear(Gray.Red);
        Assert.Equal(full * FirstShare, ToLinear(first.Red), 0.005f);
        Assert.Equal(full * SecondShare, ToLinear(second.Red), 0.005f);
        Assert.Equal(full * (FirstShare + SecondShare), ToLinear(both.Red), 0.005f);
    }

    [Fact]
    public void TheLightEverywhereAndALampAddUpAndFullLightIsTheLimit()
    {
        FillWith(Orange);
        effects.LightColor = Night;

        Color dim = DrawWithLamps(CreateLamp(0.3f));
        Color bright = DrawWithLamps(CreateLamp(1f), CreateLamp(1f));

        float expected = ToLinear(Orange.Green) * (ToLinear(Night.Green) + 0.3f);
        Assert.Equal(expected, ToLinear(dim.Green), 0.005f);
        Assert.True(bright.Red >= Orange.Red);
        Assert.InRange(bright.Red, 0.99f, 1f);
    }

    [Fact]
    public void ALampHasItsColorAndEndsAtItsReachInTheShapeOfAnEllipse()
    {
        FillWith(Color.White);
        effects.LightColor = Color.Black;
        frame.UseEffects(effects);
        frame.Draw(new Lamp(20f) { Color = Red, HeightForWidth = 0.5f });

        Image picture = renderer.Draw(frame);

        Assert.Equal(1f, picture.GetPixel(Middle, Middle).Red, 0.02f);
        Assert.Equal(0f, picture.GetPixel(Middle, Middle).Green);
        Assert.True(picture.GetPixel(Middle + 15, Middle).Red > 0.1f);
        Assert.Equal(Color.Black, picture.GetPixel(Middle, Middle + 15));
        Assert.Equal(Color.Black, picture.GetPixel(Middle + 22, Middle));

        // The light reaches the same way to the left and to the right, and up and down.
        Assert.Equal(picture.GetPixel(Middle + 10, Middle).Red, picture.GetPixel(Middle - 11, Middle).Red, 0.02f);
        Assert.Equal(picture.GetPixel(Middle, Middle + 6).Red, picture.GetPixel(Middle, Middle - 7).Red, 0.02f);
    }

    [Fact]
    public void ALampIsWhereItsPositionSays()
    {
        FillWith(Color.White);
        effects.LightColor = Color.Black;
        frame.UseEffects(effects);
        frame.Draw(new Lamp(6f) { Position = new Vector3(20f, 10f, 5f) });

        Image picture = renderer.Draw(frame);

        Assert.True(picture.GetPixel(Middle + 20, Middle - 10).Red > 0.9f);
        Assert.Equal(Color.Black, picture.GetPixel(Middle + 20, Middle + 10));
        Assert.Equal(Color.Black, picture.GetPixel(Middle, Middle));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatShinesKeepsItsColorInTheDark(bool hasSmoothEdges)
    {
        FillWith(Gray);
        DrawSprite(Orange, Vector3.Zero, 10f, new Glow(1f));
        effects.LightColor = Color.Black;
        frame.UseEffects(effects);

        Image picture = (hasSmoothEdges ? smooth : renderer).Draw(frame);

        AssertColor(Orange, picture, Middle, Middle);
        AssertColor(Color.Black, picture, Middle + 8, Middle);
    }

    [Fact]
    public void ATextShinesToo()
    {
        SpriteSheet letters = new(
            device.CreateTexture(TestImages.CreatePlain(TestFonts.PictureWidth, TestFonts.PictureHeight, Color.White)),
            pixelsPerUnit: 1f);
        effects.LightColor = Color.Black;
        frame.UseEffects(effects);
        Text text = new(TestFonts.Create(letters), "a") { LineHeight = 40f, Position = new Vector3(-20f, 20f, 0f) };

        frame.Draw(text);
        Assert.Equal(0, CountOther(renderer.Draw(frame), Color.Black));
        frame.Draw(text with { Glow = new Glow(1f) });
        Assert.True(CountOther(renderer.Draw(frame), Color.Black) > 50);
    }

    [Theory]
    [InlineData(DrawKind.Sprite)]
    [InlineData(DrawKind.SolidMesh)]
    [InlineData(DrawKind.SeeThroughMesh)]
    public void SomethingInFrontCoversTheGlow(object kindOfCover)
    {
        DrawSprite(Color.White, new Vector3(0f, 0f, -20f), 30f, new Glow(1f));

        if ((DrawKind)kindOfCover == DrawKind.Sprite)
        {
            DrawSprite(Gray, Vector3.Zero, 12f);
        }
        else
        {
            float alpha = (DrawKind)kindOfCover == DrawKind.SolidMesh ? 1f : 0.5f;
            frame.Draw(new MeshInstance(box, white.Texture) { Tint = Gray with { Alpha = alpha } });
        }

        effects.LightColor = Color.Black;
        frame.UseEffects(effects);
        Image picture = renderer.Draw(frame);

        // Two sides of the see-through box could cover it, but only the front is drawn.
        float left = (DrawKind)kindOfCover == DrawKind.SeeThroughMesh ? 0.5f : 0f;
        AssertColor(new Color(left, left, left), picture, Middle, Middle);
        AssertColor(Color.White, picture, Middle + 10, Middle);
    }

    [Fact]
    public void AHaloReachesAroundWhatShinesButGlowAloneDoesNot()
    {
        DrawSprite(Color.White, Vector3.Zero, 8f, new Glow(1f));
        effects.HaloReach = 16f;
        frame.UseEffects(effects);
        Assert.Equal(Color.Black, renderer.Draw(frame).GetPixel(Middle + 7, Middle));

        StartFrame();
        DrawSprite(Color.White, Vector3.Zero, 8f, new Glow(1f, Halo: 1f));
        frame.UseEffects(effects);
        Image picture = renderer.Draw(frame);

        float near = picture.GetPixel(Middle + 7, Middle).Red;
        float far = picture.GetPixel(Middle + 12, Middle).Red;
        Assert.True(near > far);
        Assert.True(far > 0.02f);
        Assert.Equal(Color.Black, picture.GetPixel(Middle + 28, Middle));
        Assert.Equal(near, picture.GetPixel(Middle - 8, Middle).Red, 0.03f);
        Assert.Equal(near, picture.GetPixel(Middle, Middle - 8).Red, 0.03f);
    }

    [Fact]
    public void AHaloIsAsWideAtEverySizeOfThePicture()
    {
        effects.HaloReach = 16f;
        Image small = DrawHaloAt(Size);
        Image large = DrawHaloAt(Size * 4);

        foreach (int distance in new[] { 6, 10, 14, 18 })
        {
            Assert.Equal(
                small.GetPixel(Middle + distance, Middle).Red,
                large.GetPixel((Middle + distance) * 4, Middle * 4).Red,
                0.06f);
        }
    }

    [Fact]
    public void LayersAboveTheEffectsKeepTheirColors()
    {
        FillWith(Gray);
        DrawSprite(Orange, new Vector3(-10f, 0f, 0f), 8f, layer: 3);
        DrawSprite(Orange, new Vector3(10f, 0f, 0f), 8f, layer: 4);
        frame.Draw(new MeshInstance(box, white.Texture) { Position = new Vector3(0f, 20f, 0f), Tint = Red, Layer = 5 });
        frame.DrawOnScreen(new Sprite(white) { Position = new Vector3(8f, 8f, 0f), Size = new Vector2(8f), Tint = Orange });
        SetStrongEffects();
        effects.LastLayer = 3;
        frame.UseEffects(effects);

        foreach (ImageRenderer drawing in new[] { renderer, smooth })
        {
            Image picture = drawing.Draw(frame);
            Assert.NotEqual(Orange, picture.GetPixel(Middle - 10, Middle));
            AssertColor(Orange, picture, Middle + 10, Middle);
            AssertColor(Red, picture, Middle, Middle - 20);
            AssertColor(Orange, picture, 8, 8);
        }
    }

    /// <summary>The effects go to another canvas when nothing is above them, so a frame must not see what the last one left there.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LayersAboveTheEffectsCanComeAndGo(bool hasSmoothEdges)
    {
        ImageRenderer reused = hasSmoothEdges ? smooth : renderer;
        SetStrongEffects();

        foreach (int? lastLayer in new int?[] { null, 0, null, 1, 0, null })
        {
            StartFrame();
            DrawMixedWorld(CameraView.Flat);
            DrawSprite(Orange, Vector3.Zero, 10f, new Glow(0.5f, 1f));
            effects.LastLayer = lastLayer;
            frame.UseEffects(effects);

            using ImageRenderer fresh = new(device, new ScreenSize(Size, Size), new EdgeSmoothing(hasSmoothEdges, warnings));
            Assert.Equal(fresh.Draw(frame).Pixels.ToArray(), reused.Draw(frame).Pixels.ToArray());
        }
    }

    [Fact]
    public void ThePixelsOfTheArtKeepTheirHardEdges()
    {
        // Every pixel gets darker by itself. Two with the same color stay the same, and nothing of a neighbor is mixed in.
        frame.Draw(new Sprite(varied));
        Image before = renderer.Draw(frame);
        effects.LightColor = Night;
        frame.UseEffects(effects);
        Image after = renderer.Draw(frame);

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color original = before.GetPixel(x, y);
                Color expected = new(
                    FromLinear(ToLinear(original.Red) * ToLinear(Night.Red)),
                    FromLinear(ToLinear(original.Green) * ToLinear(Night.Green)),
                    FromLinear(ToLinear(original.Blue) * ToLinear(Night.Blue)));
                AssertColor(expected, after, x, y);
            }
        }
    }

    [Fact]
    public void AMoodChangesTheColors()
    {
        FillWith(Orange);

        effects.Mood = ColorMood.None with { Colorfulness = 0f };
        Color gray = DrawMiddle();
        Assert.Equal(gray.Red, gray.Blue, 0.005f);

        effects.Mood = ColorMood.None with { Tint = new Color(1f, 0.5f, 0.25f) };
        AssertClose(new Color(0.9f, 0.3f, 0.05f), DrawMiddle());

        effects.Mood = ColorMood.None with { Contrast = 0.5f };
        AssertClose(new Color(0.7f, 0.55f, 0.35f), DrawMiddle());
    }

    [Fact]
    public void AFlashCoversTheWorldAsMuchAsItsAlphaSays()
    {
        FillWith(Color.Black);

        effects.Flash = Orange with { Alpha = 1f };
        AssertClose(Orange, DrawMiddle());

        effects.Flash = Orange with { Alpha = 0.5f };
        AssertClose(new Color(0.45f, 0.3f, 0.1f), DrawMiddle());
    }

    [Fact]
    public void OnlyTheCornersGetDark()
    {
        FillWith(Color.White);
        effects.DarkCorners = 1f;
        frame.UseEffects(effects);

        Image picture = renderer.Draw(frame);

        Assert.Equal(Color.White, picture.GetPixel(Middle, Middle));
        Assert.True(picture.GetPixel(0, 0).Red < 0.05f);
        Assert.Equal(picture.GetPixel(0, 0).Red, picture.GetPixel(Size - 1, Size - 1).Red, 0.02f);
        Assert.InRange(picture.GetPixel(0, Middle).Red, 0.3f, 0.7f);
    }

    [Fact]
    public void EvenLightKeepsPlainColorsPlainAndSoftLightHasNoWideSteps()
    {
        FillWith(Gray);
        effects.LightColor = Night;
        frame.UseEffects(effects);
        Assert.Equal(0, CountOther(renderer.Draw(frame), DrawMiddle()));

        // In very dim light, a lamp has only a few steps of brightness. Each would be a plain ring without the pattern.
        effects.LightColor = Color.Black;
        frame.UseEffects(effects);
        frame.Draw(new Lamp(32f) { Strength = 0.002f });
        Image picture = renderer.Draw(frame);
        int changes = 0;

        for (int x = 1; x < Size; x++)
        {
            changes += picture.GetPixel(x, Middle) == picture.GetPixel(x - 1, Middle) ? 0 : 1;
        }

        Assert.True(changes > 12, $"The row has only {changes} changes, so it is made of plain rings.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GlowMoodCornersAndFlashWorkWithAPerspectiveCameraInAHaze(bool hasSmoothEdges)
    {
        ImageRenderer drawing = hasSmoothEdges ? smooth : renderer;
        frame.UseCamera(new Camera { ViewHeight = Size, View = CameraView.Perspective });
        frame.UseHaze(new Haze { Color = Red, HalfDistance = 1f });
        DrawSprite(Color.White, Vector3.Zero, 12f, new Glow(1f, Halo: 1f));
        effects.LightColor = Color.Black;
        effects.HaloReach = 12f;
        frame.UseEffects(effects);

        Image picture = drawing.Draw(frame);

        // The haze has taken all of the white, and what shines is red now.
        AssertColor(Red, picture, Middle, Middle);
        Assert.True(picture.GetPixel(Middle + 9, Middle).Red > 0.05f);
        AssertColor(Color.Black, picture, 2, 2);
    }

    [Fact]
    public void ThePictureCanChangeItsSize()
    {
        foreach (SdlGpuSampleCount sampleCount in new[] { SdlGpuSampleCount.One, SdlGpuSampleCount.Four })
        {
            using ResizingRenderer resizing = new(device, sampleCount);
            SetStrongEffects();

            foreach (ScreenSize size in new ScreenSize[] { new(Size, Size), new(301, 175), new(20, 25), new(1, 1), new(Size, Size) })
            {
                frame.Begin(blend: 1f, size);
                frame.UseCamera(new Camera { ViewHeight = size.Height, View = CameraView.Flat });
                DrawSprite(Orange, Vector3.Zero, 10f, new Glow(0.5f, 1f));
                frame.Draw(new Lamp(12f));
                frame.UseEffects(effects);

                EdgeSmoothing smoothing = new(sampleCount == SdlGpuSampleCount.Four, warnings);
                using ImageRenderer expected = new(device, size, smoothing);
                Assert.Equal(expected.Draw(frame).Pixels.ToArray(), resizing.Draw(frame, size));
            }
        }
    }

    [Fact]
    public void EffectsMakeNoGarbage()
    {
        DrawMixedWorld(CameraView.Flat);
        long without = MeasureGarbage();
        DrawSprite(Orange, Vector3.Zero, 10f, new Glow(0.5f, 1f));
        frame.Draw(new Lamp(12f));
        SetStrongEffects();
        effects.LastLayer = 1;
        frame.UseEffects(effects);

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void ALaterFrameWithoutEffectsLooksAsIfThereWereNone()
    {
        DrawMixedWorld(CameraView.Flat);
        byte[] before = renderer.Draw(frame).Pixels.ToArray();
        SetStrongEffects();
        frame.UseEffects(effects);
        Assert.NotEqual(before, renderer.Draw(frame).Pixels.ToArray());

        StartFrame();
        DrawMixedWorld(CameraView.Flat);
        Assert.Equal(before, renderer.Draw(frame).Pixels.ToArray());
    }

    private static void AssertClose(Color expected, Color actual)
    {
        Assert.Equal(expected.Red, actual.Red, 0.01f);
        Assert.Equal(expected.Green, actual.Green, 0.01f);
        Assert.Equal(expected.Blue, actual.Blue, 0.01f);
    }

    private static float ToLinear(float value)
    {
        return value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    }

    private static float FromLinear(float value)
    {
        return value <= 0.0031308f ? value * 12.92f : (1.055f * MathF.Pow(value, 1f / 2.4f)) - 0.055f;
    }

    private static int CountOther(Image picture, Color color)
    {
        int count = 0;

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                count += picture.GetPixel(x, y) == color ? 0 : 1;
            }
        }

        return count;
    }

    /// <summary>It is so wide that the light in the middle of the picture is even.</summary>
    private static Lamp CreateLamp(float strength)
    {
        return new Lamp(10000f) { Strength = strength };
    }

    private long MeasureGarbage()
    {
        for (int count = 0; count < 5; count++)
        {
            renderer.Draw(frame);
        }

        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        renderer.Draw(frame);
        return GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    }

    private Image DrawHaloAt(int size)
    {
        using ImageRenderer drawing = new(device, new ScreenSize(size, size));
        frame.Begin(blend: 1f, new ScreenSize(size, size));
        frame.UseCamera(new Camera { ViewHeight = Size, View = CameraView.Flat });
        DrawSprite(Color.White, Vector3.Zero, 8f, new Glow(1f, Halo: 1f));
        frame.UseEffects(effects);
        return drawing.Draw(frame);
    }

    private Color DrawMiddle()
    {
        frame.UseEffects(effects);
        return renderer.Draw(frame).GetPixel(Middle, Middle);
    }

    private Color DrawWithLamps(params Lamp[] lamps)
    {
        Color wall = frame.BackgroundColor;
        StartFrame();
        frame.Clear(wall);

        foreach (Lamp lamp in lamps)
        {
            frame.Draw(lamp);
        }

        return DrawMiddle();
    }

    private void SetStrongEffects()
    {
        effects.LightColor = Night;
        effects.Mood = new ColorMood(new Color(1f, 0.8f, 0.6f), Colorfulness: 0.5f, Contrast: 1.2f);
        effects.DarkCorners = 0.5f;
        effects.Flash = Red with { Alpha = 0.2f };
    }

    private void StartFrame()
    {
        frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        frame.UseCamera(new Camera { ViewHeight = Size, View = CameraView.Flat });
    }

    private void FillWith(Color color)
    {
        frame.Clear(color);
    }

    private void DrawSprite(Color color, Vector3 position, float size, Glow glow = default, int layer = 0)
    {
        frame.Draw(new Sprite(white) { Position = position, Size = new Vector2(size), Tint = color, Glow = glow, Layer = layer });
    }

    /// <summary>Has sprites, a lit shape, see-through parts, more than one layer and something on the screen.</summary>
    private void DrawMixedWorld(CameraView view)
    {
        frame.Clear(new Color(0.31f, 0.52f, 0.73f));
        frame.UseCamera(new Camera { ViewHeight = Size, View = view });
        frame.UseLight(new Light());
        frame.Draw(new Sprite(varied) { Position = new Vector3(-9f, 4f, -10f) });
        frame.Draw(new MeshInstance(box, white.Texture)
        {
            Tint = Orange,
            Rotation = Quaternion.CreateFromYawPitchRoll(0.4f, 0.5f, 0.6f),
        });
        frame.Draw(new Sprite(white) { Size = new Vector2(33.3f, 7.7f), Rotation = 0.3f, Tint = Red with { Alpha = 0.4f }, Layer = 1 });
        frame.Draw(new MeshInstance(box, white.Texture) { Position = new Vector3(12f, -12f, 0f), Tint = Gray, Layer = 2 });
        frame.DrawOnScreen(new Sprite(white) { Position = new Vector3(9f, 9f, 0f), Size = new Vector2(7.5f), Tint = Orange });
    }
}
