// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>What tests need that draw small pictures with the real graphics card and look at single pixels.</summary>
/// <remarks>In a flat view, one unit of the world is one pixel, and 0,0 is the middle of the picture.</remarks>
public abstract class DrawingTest : IDisposable
{
    protected const int Size = 64;
    protected const int Middle = Size / 2;

    protected static readonly Color Gray = new(0.5f, 0.5f, 0.5f);
    protected static readonly Color Red = new(1f, 0f, 0f);
    protected static readonly Color Orange = new(0.9f, 0.6f, 0.2f);

    private readonly StringWriter warnings = new();

    protected DrawingTest(GraphicsCard graphicsCard)
    {
        Device = graphicsCard.Device;
        Renderer = new ImageRenderer(Device, new ScreenSize(Size, Size));
        Smooth = CreateRenderer(new ScreenSize(Size, Size), hasSmoothEdges: true);
        Frame = new Frame(Device);
        White = new SpriteSheet(Device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White)), pixelsPerUnit: 1f);
        Box = Device.CreateMesh(MeshData.CreateBox(new Vector3(12f)));
        StartFrame();
    }

    internal GraphicsDevice Device { get; }

    internal ImageRenderer Renderer { get; }

    internal ImageRenderer Smooth { get; }

    internal Frame Frame { get; }

    /// <summary>A single white pixel that is one unit large.</summary>
    internal SpriteSheet White { get; }

    /// <summary>A box that is 12 units long on each side.</summary>
    internal Mesh Box { get; }

    public virtual void Dispose()
    {
        Box.Dispose();
        White.Texture.Dispose();
        Smooth.Dispose();
        Renderer.Dispose();
        GC.SuppressFinalize(this);
    }

    internal ImageRenderer CreateRenderer(ScreenSize size, bool hasSmoothEdges)
    {
        return new ImageRenderer(Device, size, new EdgeSmoothing(hasSmoothEdges, warnings));
    }

    internal Image Draw(bool hasSmoothEdges = false)
    {
        return (hasSmoothEdges ? Smooth : Renderer).Draw(Frame);
    }

    protected static float ToLinear(float value)
    {
        return value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    }

    protected static float FromLinear(float value)
    {
        return value <= 0.0031308f ? value * 12.92f : (1.055f * MathF.Pow(value, 1f / 2.4f)) - 0.055f;
    }

    protected static Color CreateGray(float value)
    {
        return new Color(value, value, value);
    }

    protected void StartFrame(CameraView view = CameraView.Flat)
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        Frame.UseCamera(new Camera { ViewHeight = Size, View = view });
    }

    protected void DrawSprite(Color color, Vector3 position, float size, Glow glow = default, int layer = 0)
    {
        Frame.Draw(new Sprite(White) { Position = position, Size = new Vector2(size), Tint = color, Glow = glow, Layer = layer });
    }

    /// <summary>Gives how many bytes of garbage the frame makes once everything is warm.</summary>
    protected long MeasureGarbage()
    {
        for (int count = 0; count < 5; count++)
        {
            Renderer.Draw(Frame);
        }

        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        Renderer.Draw(Frame);
        return GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    }

    /// <summary>Draws at many sizes with one renderer, and compares each picture with one that a new renderer draws.</summary>
    protected void AssertThePictureCanChangeItsSize(bool hasSmoothEdges, Action drawWorld)
    {
        using ResizingRenderer resizing = new(Device, hasSmoothEdges ? Sdl3.SdlGpuSampleCount.Four : Sdl3.SdlGpuSampleCount.One);

        foreach (ScreenSize size in new ScreenSize[] { new(Size, Size), new(301, 175), new(20, 25), new(1, 1), new(Size, Size) })
        {
            Frame.Begin(blend: 1f, size);
            drawWorld();

            using ImageRenderer expected = CreateRenderer(size, hasSmoothEdges);
            Assert.Equal(expected.Draw(Frame).Pixels.ToArray(), resizing.Draw(Frame, size));
        }
    }
}
