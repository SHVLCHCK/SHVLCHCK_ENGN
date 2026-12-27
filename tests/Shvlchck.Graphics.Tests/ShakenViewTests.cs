// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>What a shaking view changes in a picture, and what it leaves alone.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class ShakenViewTests : IDisposable
{
    private static readonly ScreenSize PixelArtScreen = new(64, 48) { ArtPixelsPerUnit = 4 };

    private readonly GraphicsDevice device;
    private readonly Frame frame;
    private readonly SpriteSheet white;

    public ShakenViewTests(GraphicsCard graphicsCard)
    {
        device = graphicsCard.Device;
        frame = new Frame(device);
        white = new SpriteSheet(device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White), TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }

    public void Dispose()
    {
        white.Texture.Dispose();
    }

    /// <summary>A unit is 12 pixels wide here. The view goes right and up, so everything in the world goes left and down.</summary>
    [Fact]
    public void PixelArtMovesByWholePixelsAndTheScreenStandsStill()
    {
        using ImageRenderer renderer = new(device, PixelArtScreen);
        Image calm = DrawScene(renderer, Vector2.Zero);
        Image shaken = DrawScene(renderer, new Vector2(3.2f / 12f, 1.9f / 12f));

        for (int y = 8; y < calm.Height - 2; y++)
        {
            for (int x = 0; x < calm.Width - 3; x++)
            {
                Assert.Equal(calm.GetPixel(x + 3, y - 2), shaken.GetPixel(x, y));
            }
        }

        for (int x = 0; x < calm.Width; x++)
        {
            Assert.Equal(calm.GetPixel(x, 1), shaken.GetPixel(x, 1));
        }

        Assert.NotEqual(calm.Pixels.ToArray(), shaken.Pixels.ToArray());
    }

    [Fact]
    public void ItCountsAlsoWhenTheCameraComesLaterAndEndsWithThePicture()
    {
        Camera camera = CreateCamera();
        frame.Begin(blend: 1f, PixelArtScreen);
        frame.UseCamera(camera);
        Vector3 calm = frame.CameraPose.Target;
        frame.ShakeView(Vector2.One);
        Vector3 shaken = frame.CameraPose.Target;

        frame.Begin(blend: 1f, PixelArtScreen);
        frame.ShakeView(Vector2.One);
        frame.UseCamera(camera);
        Assert.Equal(shaken, frame.CameraPose.Target);
        Assert.NotEqual(calm, shaken);

        frame.Begin(blend: 1f, PixelArtScreen);
        frame.UseCamera(camera);
        Assert.Equal(calm, frame.CameraPose.Target);
    }

    [Fact]
    public void TheCameraStillFindsTheSamePlace()
    {
        Camera camera = CreateCamera();
        Vector2 mouse = new(20f, 30f);
        Vector3? before = camera.ScreenToWorld(mouse, PixelArtScreen);
        frame.Begin(blend: 1f, PixelArtScreen);
        frame.UseCamera(camera);

        frame.ShakeView(new Vector2(0.4f, -0.3f));

        Assert.Equal(before, camera.ScreenToWorld(mouse, PixelArtScreen));
    }

    /// <summary>The whole camera moves aside. It does not turn, and nothing gets nearer.</summary>
    [Fact]
    public void AViewWithDepthMovesAside()
    {
        Camera camera = new()
        {
            View = CameraView.Perspective,
            ViewHeight = 10f,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f),
        };
        CameraPose calm = new(camera, new ScreenSize(160, 90));

        CameraPose shaken = calm.Move(new Vector2(2f, 1f));

        // This camera looks along -X, so -Z is on its right.
        Assert.True(Vector3.Distance(calm.Target + new Vector3(0f, 1f, -2f), shaken.Target) < 0.0001f);
        Assert.True(Vector3.Distance(calm.Eye!.Value + new Vector3(0f, 1f, -2f), shaken.Eye!.Value) < 0.0001f);
        Assert.Equal((calm.Forward, calm.ViewHeight), (shaken.Forward, shaken.ViewHeight));
    }

    [Fact]
    public void AWrongOffsetIsFoundAtOnce()
    {
        Assert.Throws<ArgumentException>(() => frame.ShakeView(new Vector2(float.NaN, 0f)));
    }

    private static Camera CreateCamera()
    {
        return new Camera { Target = new Vector3(0.123f, 0.456f, 0f), ViewHeight = 4f, MinimumViewWidth = 5f };
    }

    /// <summary>Draws things that are all on uneven places, and a line on the screen in the rows at the top.</summary>
    private Image DrawScene(ImageRenderer renderer, Vector2 offset)
    {
        frame.Begin(blend: 1f, PixelArtScreen);
        frame.UseCamera(CreateCamera());
        frame.ShakeView(offset);

        for (int number = 0; number < 12; number++)
        {
            frame.Draw(new Sprite(white)
            {
                Position = new Vector3((number * 0.437f) - 2.4f, (number * 0.171f) - 1.1f, 0f),
                Size = new Vector2(0.25f, 0.5f),
                Tint = new Color(1f, number / 12f, 0.2f),
            });
        }

        frame.DrawOnScreen(new Sprite(white) { Position = new Vector3(30f, 1.5f, 0f), Size = new Vector2(21f, 3f) });
        return renderer.Draw(frame);
    }
}
