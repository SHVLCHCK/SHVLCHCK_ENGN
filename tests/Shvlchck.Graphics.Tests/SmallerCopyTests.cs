// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Checks the smaller copies of pictures: how they are calculated, and what they do on the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class SmallerCopyTests : IDisposable
{
    private const int Size = 32;

    private static readonly PackedColor White = new(255, 255, 255, 255);
    private static readonly PackedColor Black = new(0, 0, 0, 255);

    private readonly GraphicsDevice device;
    private readonly ImageRenderer renderer;
    private readonly Frame frame;

    public SmallerCopyTests(GraphicsCard graphicsCard)
    {
        device = graphicsCard.Device;
        renderer = new ImageRenderer(device, new ScreenSize(Size, Size));
        frame = new Frame(device);
    }

    public void Dispose()
    {
        renderer.Dispose();
    }

    [Fact]
    public void EachPixelIsTheAverageOfThoseThatItCovers()
    {
        PackedColor[] copy = SmallerCopy.Create([White, White, White, Black, White, White, Black, Black], width: 4, height: 2);

        Assert.Equal([White, new PackedColor(64, 64, 64, 255)], copy);
    }

    [Theory]
    [InlineData(5, 3, 2, 1)]
    [InlineData(1, 4, 1, 2)]
    [InlineData(7, 1, 3, 1)]
    public void AnOddLengthLosesNoPixel(int width, int height, int newWidth, int newHeight)
    {
        PackedColor[] pixels = [.. Enumerable.Repeat(Black, width * height)];
        pixels[^1] = White;

        PackedColor[] copy = SmallerCopy.Create(pixels, width, height);

        Assert.Equal(newWidth * newHeight, copy.Length);
        Assert.True(copy[^1].Red > 0, "The last pixel has left no trace.");
    }

    [Fact]
    public void AClearPixelAddsNoColor()
    {
        PackedColor red = new(255, 0, 0, 255);

        PackedColor[] copy = SmallerCopy.Create([red, default, red, default], width: 2, height: 2);

        Assert.Equal([new PackedColor(128, 0, 0, 128)], copy);
    }

    [Theory]
    [InlineData(16, 16, 2, 2)]
    [InlineData(16, 4, 100, 4)]
    [InlineData(1, 1, 5, 0)]
    [InlineData(16, 16, 0, 0)]
    public void ThereAreNeverMoreCopiesThanAPictureCanHave(int width, int height, int wanted, int expected)
    {
        using GraphicsDevice withoutCard = GraphicsDevice.CreateWithoutCard();

        foreach (GraphicsDevice made in (GraphicsDevice[])[device, withoutCard])
        {
            using Texture texture = made.CreateTexture(new Image(width, height), smallerCopies: wanted);
            Assert.Equal(expected, texture.SmallerCopies);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => device.CreateTexture(new Image(1, 1), smallerCopies: -1));
    }

    /// <summary>Black and white lines that are much thinner than a pixel must look gray, wherever they are.</summary>
    [Theory]
    [InlineData(TextureFilter.Smooth)]
    [InlineData(TextureFilter.Pixelated)]
    public void ThinLinesOnlyStayCalmWithCopies(TextureFilter filter)
    {
        using Texture without = device.CreateTexture(CreateLines(), filter);
        using Texture with = device.CreateTexture(CreateLines(), filter, smallerCopies: 3);

        Assert.True(MeasureContrast(without) > 0.3f);
        Assert.InRange(MeasureContrast(with), 0f, 0.02f);
    }

    [Theory]
    [InlineData(TextureFilter.Smooth)]
    [InlineData(TextureFilter.Pixelated)]
    public void ALargerPictureLooksTheSameWithCopies(TextureFilter filter)
    {
        using Texture without = device.CreateTexture(CreateLines(), filter);
        using Texture with = device.CreateTexture(CreateLines(), filter, smallerCopies: 3);

        Assert.Equal(Draw(without, size: 1024f).Pixels, Draw(with, size: 1024f).Pixels);
    }

    /// <summary>Lines go up and down, one pixel black and one white.</summary>
    private static Image CreateLines()
    {
        Image image = new(256, 256);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image.SetPixel(x, y, x % 2 == 0 ? Color.Black : Color.White);
            }
        }

        return image;
    }

    private Image Draw(Texture texture, float size)
    {
        frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        frame.UseCamera(new Camera { ViewHeight = Size });
        frame.Draw(new Sprite(new SpriteSheet(texture, pixelsPerUnit: 1f)) { Size = new Vector2(size) });
        return renderer.Draw(frame);
    }

    /// <summary>Draws the lines 7 times smaller, and gives the difference between the brightest and the darkest pixel.</summary>
    private float MeasureContrast(Texture texture)
    {
        Image picture = Draw(texture, size: 256f / 7f);
        List<float> brightness = [.. Enumerable.Range(0, Size).Select(x => picture.GetPixel(x, Size / 2).Red)];
        return brightness.Max() - brightness.Min();
    }
}
