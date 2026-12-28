// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Makes copies of a picture that are half as wide and high, for things that are farther away.</summary>
internal static class SmallerCopy
{
    /// <summary>Counts how many copies are possible, until one is a single pixel.</summary>
    public static int CountPossible(int width, int height)
    {
        return BitOperations.Log2((uint)Math.Max(width, height));
    }

    /// <summary>Halves a length. An odd one is rounded down, but never below 1.</summary>
    public static int Halve(int length)
    {
        return Math.Max(1, length / 2);
    }

    /// <summary>
    /// Makes the next smaller copy. Each of its pixels is the average of everything that it covers, so nothing thin is lost by chance.
    /// </summary>
    /// <param name="pixels">The rows of the picture, with colors that are scaled by their alpha. A clear pixel then adds no color.</param>
    /// <param name="width">The width of the picture.</param>
    /// <param name="height">The height of the picture.</param>
    public static PackedColor[] Create(ReadOnlySpan<PackedColor> pixels, int width, int height)
    {
        int newWidth = Halve(width);
        int newHeight = Halve(height);
        PackedColor[] copy = new PackedColor[newWidth * newHeight];

        for (int y = 0; y < newHeight; y++)
        {
            (int top, int bottom) = FindCovered(y, height, newHeight);

            for (int x = 0; x < newWidth; x++)
            {
                (int left, int right) = FindCovered(x, width, newWidth);
                copy[(y * newWidth) + x] = Average(pixels, width, left, right, top, bottom);
            }
        }

        return copy;
    }

    /// <summary>Finds the pixels that a pixel of the copy covers. The last one of an odd length covers three.</summary>
    private static (int First, int AfterLast) FindCovered(int index, int length, int newLength)
    {
        return (index * length / newLength, (index + 1) * length / newLength);
    }

    private static PackedColor Average(ReadOnlySpan<PackedColor> pixels, int width, int left, int right, int top, int bottom)
    {
        int red = 0;
        int green = 0;
        int blue = 0;
        int alpha = 0;

        for (int y = top; y < bottom; y++)
        {
            foreach (PackedColor pixel in pixels[((y * width) + left)..((y * width) + right)])
            {
                red += pixel.Red;
                green += pixel.Green;
                blue += pixel.Blue;
                alpha += pixel.Alpha;
            }
        }

        int count = (right - left) * (bottom - top);
        return new PackedColor(Divide(red, count), Divide(green, count), Divide(blue, count), Divide(alpha, count));
    }

    private static byte Divide(int sum, int count)
    {
        return (byte)((sum + (count / 2)) / count);
    }
}
