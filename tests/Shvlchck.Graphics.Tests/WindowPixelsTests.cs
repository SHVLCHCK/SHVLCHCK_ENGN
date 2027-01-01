// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Tests;

public sealed class WindowPixelsTests
{
    [Theory]
    [InlineData((int)SdlGpuTextureFormat.Rgba8, 10, 30)]
    [InlineData((int)SdlGpuTextureFormat.Bgra8, 30, 10)]
    public void TheColorsAreInTheOrderOfTheWindowAndNeverSeeThrough(int format, int red, int blue)
    {
        Image image = WindowPixels.ToImage([10, 20, 30, 0], new ScreenSize(1, 1), (SdlGpuTextureFormat)format);

        Assert.Equal([(byte)red, 20, (byte)blue, 255], image.Pixels.ToArray());
    }

    [Fact]
    public void AWindowWithOtherPixelsIsNamed()
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(
            () => WindowPixels.ToImage(new byte[4], new ScreenSize(1, 1), (SdlGpuTextureFormat)99));

        Assert.Contains("99", error.Message, StringComparison.Ordinal);
    }
}
