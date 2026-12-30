// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Compares the pixels of a drawn picture with colors, and allows for a little rounding.</summary>
internal static class PictureAssert
{
    private const float Tolerance = 2.5f / 255f;

    public static void AssertPlain(Color expected, Image picture)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                AssertColor(expected, picture, x, y);
            }
        }
    }

    /// <summary>Compares two pictures, where each color may differ by a few of its 255 steps.</summary>
    public static void AssertAlike(Image expected, Image actual, int mostDifference)
    {
        ReadOnlySpan<byte> first = expected.Pixels;
        ReadOnlySpan<byte> second = actual.Pixels;
        Assert.Equal(first.Length, second.Length);

        for (int index = 0; index < first.Length; index++)
        {
            int pixel = index / Image.BytesPerPixel;

            if (Math.Abs(first[index] - second[index]) > mostDifference)
            {
                Assert.Fail(
                    $"The pixel at ({pixel % expected.Width}, {pixel / expected.Width}) should be about "
                        + $"{expected.GetPixel(pixel % expected.Width, pixel / expected.Width)}, but it is "
                        + $"{actual.GetPixel(pixel % expected.Width, pixel / expected.Width)}.");
            }
        }
    }

    public static void AssertColor(Color expected, Image picture, int x, int y)
    {
        Color actual = picture.GetPixel(x, y);

        bool isClose = MathF.Abs(expected.Red - actual.Red) <= Tolerance
            && MathF.Abs(expected.Green - actual.Green) <= Tolerance
            && MathF.Abs(expected.Blue - actual.Blue) <= Tolerance
            && MathF.Abs(expected.Alpha - actual.Alpha) <= Tolerance;

        Assert.True(isClose, $"The pixel at ({x}, {y}) should be {expected}, but it is {actual}.");
    }
}
