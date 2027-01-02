// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Turns the pixels of a window into a picture.</summary>
internal static class WindowPixels
{
    /// <summary>Gives the picture. A window is never see-through, so what the pixels say about that does not count.</summary>
    /// <param name="pixels">The four bytes of each pixel, in the order of the format.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="format">The kind of pixels that the window has.</param>
    /// <exception cref="ShvlchckException">Thrown when the window has pixels of another kind, such as on a screen for very bright pictures.</exception>
    public static Image ToImage(ReadOnlySpan<byte> pixels, ScreenSize size, SdlGpuTextureFormat format)
    {
        (int red, int blue) = format switch
        {
            SdlGpuTextureFormat.Rgba8 => (0, 2),
            SdlGpuTextureFormat.Bgra8 => (2, 0),
            _ => throw new ShvlchckException(
                GraphicsErrorCodes.DrawingFailed, $"The window has pixels of the kind {(int)format}, which cannot be read."),
        };

        Image image = new(size.Width, size.Height);
        Span<byte> result = image.Pixels;

        for (int start = 0; start < result.Length; start += Image.BytesPerPixel)
        {
            result[start] = pixels[start + red];
            result[start + 1] = pixels[start + 1];
            result[start + 2] = pixels[start + blue];
            result[start + 3] = byte.MaxValue;
        }

        return image;
    }
}
