// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws pictures that are used in other pictures, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class DrawnPictureTests : IDisposable
{
    private const int Size = 32;

    private static readonly Color Green = new(0f, 1f, 0f);
    private static readonly Color Red = new(1f, 0f, 0f);

    private readonly GraphicsDevice device;
    private readonly ImageRenderer renderer;
    private readonly Frame frame;
    private readonly DrawnPicture picture;

    public DrawnPictureTests(GraphicsCard graphicsCard)
    {
        device = graphicsCard.Device;
        renderer = new ImageRenderer(device, new ScreenSize(Size, Size));
        frame = new Frame(device);
        picture = new DrawnPicture(device, 16, 8, TextureFilter.Pixelated);
    }

    public void Dispose()
    {
        picture.Dispose();
        renderer.Dispose();
    }

    [Fact]
    public void ItIsBlackUntilItIsDrawn()
    {
        AssertPlain(Color.Black, ShowPicture());
    }

    [Fact]
    public void ItShowsWhatWasDrawnLast()
    {
        picture.Draw(inside => inside.Clear(Green));
        AssertPlain(Green, ShowPicture());
        AssertPlain(Green, ShowPicture());

        picture.Draw(inside => inside.Clear(Red));
        AssertPlain(Red, ShowPicture());
    }

    [Fact]
    public void ASeeThroughPictureShowsWhatIsBehindItWhereNothingWasDrawn()
    {
        using DrawnPicture seeThrough = new(device, 16, 16, TextureFilter.Pixelated, isSeeThrough: true);
        picture.Draw(inside => inside.Clear(Green));
        seeThrough.Draw(inside =>
        {
            inside.Clear(Red);
            inside.DrawOnScreen(new Sprite(new SpriteSheet(picture.Texture, pixelsPerUnit: 1f))
            {
                Position = new System.Numerics.Vector3(4f, 8f, 0f),
                Size = new System.Numerics.Vector2(8f, 16f),
                Tint = Color.White with { Alpha = 0.5f },
            });
        });

        frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        frame.Clear(new Color(0f, 0f, 1f));
        DrawPicture(frame, seeThrough);
        Image shown = renderer.Draw(frame);

        AssertColor(new Color(0f, 0f, 1f), shown, 24, 16);
        AssertColor(new Color(0f, 0.5f, 0.5f), shown, 8, 16);
    }

    [Fact]
    public void OnePictureCanShowAnother()
    {
        using DrawnPicture outer = new(device, 16, 16, TextureFilter.Pixelated);
        picture.Draw(inside => inside.Clear(Green));

        outer.Draw(inside => DrawPicture(inside, picture));

        AssertPlain(Green, ShowPicture(outer));
    }

    [Fact]
    public void ItCannotShowItself()
    {
        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => picture.Draw(inside => DrawPicture(inside, picture)));

        Assert.Contains("cannot show itself", exception.Message);
        picture.Draw(inside => inside.Clear(Green));
        AssertPlain(Green, ShowPicture());
    }

    private Image ShowPicture(DrawnPicture? shown = null)
    {
        frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        DrawPicture(frame, shown ?? picture);
        return renderer.Draw(frame);
    }

    /// <summary>Covers everything with a picture.</summary>
    private static void DrawPicture(Frame target, DrawnPicture shown)
    {
        target.DrawOnScreen(new Sprite(new SpriteSheet(shown.Texture, pixelsPerUnit: 1f))
        {
            Position = new System.Numerics.Vector3(target.ScreenSize.Width / 2f, target.ScreenSize.Height / 2f, 0f),
            Size = new System.Numerics.Vector2(target.ScreenSize.Width, target.ScreenSize.Height),
        });
    }
}

/// <summary>Uses such pictures as a game without a window does.</summary>
public sealed class DrawnPictureWithoutCardTests
{
    [Fact]
    public void WithoutACardEverythingButTheColorsWorks()
    {
        GraphicsDevice device = GraphicsDevice.CreateWithoutCard();
        using DrawnPicture picture = new(device, 20, 10);
        int draws = 0;

        picture.Draw(frame =>
        {
            Assert.Equal(new ScreenSize(20, 10), frame.ScreenSize);
            Assert.Equal(0.25f, frame.Blend);
            draws++;
        }, blend: 0.25f);

        Assert.Equal(1, draws);
        Assert.Equal((20, 10), (picture.Texture.Width, picture.Texture.Height));
    }

    [Fact]
    public void AFreedPictureCannotBeDrawn()
    {
        DrawnPicture picture = new(GraphicsDevice.CreateWithoutCard(), 4, 4);
        picture.Dispose();

        Assert.Throws<ObjectDisposedException>(() => picture.Draw(_ => { }));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(4, Image.LargestSize + 1)]
    public void ASizeOutsideTheLimitsIsRefused(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DrawnPicture(GraphicsDevice.CreateWithoutCard(), width, height));
    }
}
