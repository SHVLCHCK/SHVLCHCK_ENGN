// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Platform;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Videos.Tests;

/// <summary>Draws pictures of videos with the real graphics card.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class VideoDrawingTests
{
    /// <summary>One picture of the short intro in which its writing is complete. A person has looked at the saved one.</summary>
    [Fact]
    public void APictureOfTheIntroHasTheRightColors()
    {
        IntroVideos.UseDecodersOrSkip();
        VideoPicture picture = FindPicture(IntroVideos.Short, seconds: 2.5);
        SavedPicture.AssertLooksLike("intro-short.png", Draw(picture, new ScreenSize(480, 270)));
    }

    /// <summary>The numbers of the standard BT.709 for a few plain colors.</summary>
    [Theory]
    [InlineData(16, 128, 128, 0, 0, 0)]
    [InlineData(235, 128, 128, 255, 255, 255)]
    [InlineData(126, 128, 128, 128, 128, 128)]
    [InlineData(63, 102, 240, 255, 0, 0)]
    [InlineData(173, 42, 26, 0, 255, 0)]
    [InlineData(32, 240, 118, 0, 0, 255)]
    public void BrightnessAndTwoColorsBecomeRedGreenAndBlue(
        byte brightness, byte blue, byte red, int expectedRed, int expectedGreen, int expectedBlue)
    {
        Color color = Draw(CreatePlain(64, 32, brightness, blue, red), new ScreenSize(64, 32)).GetPixel(20, 10);

        Assert.Equal(expectedRed, color.Red * 255f, tolerance: 2f);
        Assert.Equal(expectedGreen, color.Green * 255f, tolerance: 2f);
        Assert.Equal(expectedBlue, color.Blue * 255f, tolerance: 2f);
    }

    [Theory]
    [InlineData(64, 36, 64, 36)]
    [InlineData(100, 36, 64, 36)]
    [InlineData(64, 100, 64, 36)]
    [InlineData(37, 90, 37, 21)]
    public void AWindowOfAnotherShapeHasBlackBars(int width, int height, int videoWidth, int videoHeight)
    {
        Image image = Draw(CreatePlain(128, 72, brightness: 235, blue: 128, red: 128), new ScreenSize(width, height));
        int brightPixels = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                brightPixels += image.GetPixel(x, y).Green > 0.5f ? 1 : 0;
            }
        }

        Assert.InRange(brightPixels, (videoWidth - 1) * (videoHeight - 1), (videoWidth + 1) * (videoHeight + 1));
        Assert.True(image.GetPixel(width / 2, height / 2).Green > 0.99f);
        Assert.Equal(width == videoWidth && height == videoHeight, image.GetPixel(0, 0).Green > 0.5f);
        Assert.Equal(1f, image.GetPixel(0, 0).Alpha);
    }

    /// <summary>Rows of pixels go to the graphics card with gaps, which must not move or bend the picture.</summary>
    [Fact]
    public void EveryPixelIsInItsPlace()
    {
        VideoPicture picture = CreatePlain(70, 38, brightness: 16, blue: 128, red: 128);
        picture.Brightness[(29 * 70) + 53] = 235;
        Image image = Draw(picture, new ScreenSize(70, 38));

        for (int y = 0; y < 38; y++)
        {
            for (int x = 0; x < 70; x++)
            {
                Assert.Equal(x == 53 && y == 29, image.GetPixel(x, y).Green > 0.5f);
            }
        }
    }

    private static Image Draw(VideoPicture picture, ScreenSize size)
    {
        return SavedPicture.Draw(() =>
        {
            using PlatformSession platform = new();
            using GraphicsDevice device = new(debugMode: true);
            using ImageRenderer renderer = new(device, size);
            return renderer.Draw(new VideoPlanes(new ScreenSize(picture.Width, picture.Height), picture.Brightness, picture.Blue, picture.Red));
        });
    }

    private static VideoPicture CreatePlain(int width, int height, byte brightness, byte blue, byte red)
    {
        VideoPicture picture = new(width, height);
        Array.Fill(picture.Brightness, brightness);
        Array.Fill(picture.Blue, blue);
        Array.Fill(picture.Red, red);
        return picture;
    }

    private static VideoPicture FindPicture(string fileName, double seconds)
    {
        using VideoStream video = new(fileName, IntroVideos.Read(fileName));

        while (true)
        {
            Assert.False(video.IsFinished);

            if (video.Peek() is null)
            {
                Thread.Sleep(1);
                continue;
            }

            VideoPicture picture = video.Take();

            if (picture.Seconds >= seconds)
            {
                return picture;
            }

            video.Return(picture);
        }
    }
}
