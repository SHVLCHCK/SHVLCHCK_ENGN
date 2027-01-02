// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Jpg;
using Shvlchck.Graphics.Png;

namespace Shvlchck.Graphics;

/// <summary>A picture in ordinary memory. Make a <see cref="Texture"/> from it to draw it.</summary>
/// <remarks>Each pixel keeps red, green, blue and alpha in 8 bits each. Alpha does not change the other three.</remarks>
public sealed class Image
{
    /// <summary>The largest width and height that an image can have, which is also the limit for textures.</summary>
    public const int LargestSize = 16384;

    /// <summary>Red, green, blue and alpha take one byte each.</summary>
    internal const int BytesPerPixel = 4;

    private readonly byte[] pixels;

    /// <summary>Creates a fully see-through picture.</summary>
    /// <param name="width">The width in pixels, from 1 to <see cref="LargestSize"/>.</param>
    /// <param name="height">The height in pixels, from 1 to <see cref="LargestSize"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the width or height is outside its limits.
    /// </exception>
    public Image(int width, int height)
    {
        ThrowIfOutsideLimits(width, nameof(width));
        ThrowIfOutsideLimits(height, nameof(height));

        Width = width;
        Height = height;
        pixels = new byte[width * height * BytesPerPixel];
    }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; }

    /// <summary>All pixels as red, green, blue and alpha bytes, in rows from left to right that start at the top.</summary>
    internal Span<byte> Pixels => pixels;

    /// <summary>Reads a PNG or JPG picture from the game's data.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as "art/ball.png" or "art/castle.jpg".</param>
    /// <returns>The picture. A JPG picture is never see-through.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, is damaged, is neither a PNG nor an ordinary JPG picture, or is larger than
    /// <see cref="LargestSize"/>.
    /// </exception>
    public static Image Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() => Read(data.ReadBytes(fileName), fileName));
    }

    /// <summary>Reads a PNG or JPG picture that is not in the game's data. What is in the file decides, and not its name.</summary>
    /// <remarks>
    /// Every kind of PNG works, as <see cref="FromPng"/> says. Of JPG, the ordinary kind works, which is called baseline, in
    /// color or in gray. A progressive JPG does not work, and neither does one with the colors of a printer. Color profiles
    /// are ignored, and so is the note of a camera that a photo lies on its side.
    /// </remarks>
    /// <param name="contents">The contents of the file.</param>
    /// <param name="fileName">The file's name, which error messages mention.</param>
    /// <returns>The picture. A JPG picture is never see-through.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the contents are damaged, are neither a PNG nor an ordinary JPG picture, or are larger than
    /// <see cref="LargestSize"/>.
    /// </exception>
    public static Image Read(ReadOnlySpan<byte> contents, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return JpgFormat.IsJpg(contents) ? JpgDecoder.Decode(contents, fileName) : PngDecoder.Decode(contents, fileName);
    }

    /// <summary>Reads a PNG picture that is not in the game's data, such as one that a test compares a screenshot with.</summary>
    /// <remarks>
    /// Every kind of PNG works. Pictures with 16 bits for each color are reduced to 8. Color profiles and gamma values
    /// inside the file are ignored, so save pictures as ordinary sRGB.
    /// </remarks>
    /// <param name="png">The contents of the PNG file.</param>
    /// <param name="fileName">The file's name, which error messages mention.</param>
    /// <returns>The picture.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the contents are damaged, are not a PNG picture, or are larger than <see cref="LargestSize"/>.
    /// </exception>
    public static Image FromPng(ReadOnlySpan<byte> png, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return PngDecoder.Decode(png, fileName);
    }

    /// <summary>Turns the picture into the contents of a PNG file.</summary>
    /// <returns>The contents of the PNG file.</returns>
    public byte[] ToPng()
    {
        return PngEncoder.Encode(this);
    }

    /// <summary>Saves the picture as a PNG file, replacing the file if it exists.</summary>
    /// <param name="path">Where to save it. The folder must exist.</param>
    public void SavePng(string path)
    {
        File.WriteAllBytes(path, ToPng());
    }

    /// <summary>Gets the color of one pixel.</summary>
    /// <param name="x">How many pixels from the left, starting at 0.</param>
    /// <param name="y">How many pixels from the top, starting at 0.</param>
    /// <returns>The color.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the pixel is outside the picture.
    /// </exception>
    public Color GetPixel(int x, int y)
    {
        return PackedColor.FromBytes(pixels.AsSpan(GetPixelStart(x, y), BytesPerPixel)).ToColor();
    }

    /// <summary>Changes the color of one pixel.</summary>
    /// <param name="x">How many pixels from the left, starting at 0.</param>
    /// <param name="y">How many pixels from the top, starting at 0.</param>
    /// <param name="color">The new color, which is rounded to 8 bits for each part.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the pixel is outside the picture.
    /// </exception>
    public void SetPixel(int x, int y, Color color)
    {
        PackedColor.From(color).CopyTo(pixels.AsSpan(GetPixelStart(x, y), BytesPerPixel));
    }

    private static void ThrowIfOutsideLimits(int size, string parameterName)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1, parameterName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, LargestSize, parameterName);
    }

    /// <summary>Gives how solid each pixel of a part of the picture is, row by row.</summary>
    internal byte[] CopyAlpha(PixelRegion region)
    {
        byte[] alpha = new byte[region.Width * region.Height];

        for (int row = 0; row < region.Height; row++)
        {
            for (int column = 0; column < region.Width; column++)
            {
                int start = GetPixelStart(region.X + column, region.Y + row);
                alpha[(row * region.Width) + column] = pixels[start + BytesPerPixel - 1];
            }
        }

        return alpha;
    }

    private int GetPixelStart(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);

        return ((y * Width) + x) * BytesPerPixel;
    }
}
