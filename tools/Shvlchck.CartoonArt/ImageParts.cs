// 270102_code
// 270102_documentation
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt;

/// <summary>Finds, cuts and copies parts of finished pictures.</summary>
internal static class ImageParts
{
    /// <summary>Finds the smallest part that holds everything that can be seen, or null when nothing can.</summary>
    public static (int Left, int Top, int Width, int Height)? FindFilled(Image image)
    {
        (int left, int top, int right, int bottom) = (image.Width, image.Height, -1, -1);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.GetPixel(x, y).Alpha > 0f)
                {
                    (left, top) = (Math.Min(left, x), Math.Min(top, y));
                    (right, bottom) = (Math.Max(right, x), Math.Max(bottom, y));
                }
            }
        }

        return right < 0 ? null : (left, top, right - left + 1, bottom - top + 1);
    }

    /// <summary>Cuts a part out of a picture.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="left">How far the part is from its left side.</param>
    /// <param name="top">How far it is from its top.</param>
    /// <param name="width">The width of the part.</param>
    /// <param name="height">The height of the part.</param>
    public static Image Cut(Image image, int left, int top, int width, int height)
    {
        Image part = new(width, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                part.SetPixel(x, y, image.GetPixel(left + x, top + y));
            }
        }

        return part;
    }

    /// <summary>Copies a whole picture into another one, what is empty in it included.</summary>
    /// <param name="from">The picture.</param>
    /// <param name="to">The picture that changes.</param>
    /// <param name="left">How far from its left side.</param>
    /// <param name="top">How far from its top.</param>
    public static void Copy(Image from, Image to, int left, int top)
    {
        for (int y = 0; y < from.Height; y++)
        {
            for (int x = 0; x < from.Width; x++)
            {
                to.SetPixel(left + x, top + y, from.GetPixel(x, y));
            }
        }
    }
}
