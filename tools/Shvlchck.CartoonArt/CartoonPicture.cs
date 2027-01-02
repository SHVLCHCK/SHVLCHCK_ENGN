// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt;

/// <summary>A part of a picture, in pixels from the place on which the drawn piece hangs. X counts to the right and Y down.</summary>
internal readonly record struct PixelWindow(int Left, int Top, int Width, int Height);

/// <summary>What the painter makes. All three hang on the same place.</summary>
/// <param name="Inside">The shapes with the lines between them.</param>
/// <param name="Line">Their dark shape, which is a little larger.</param>
/// <param name="Shadow">Their shadow on the ground, or null without ground.</param>
internal sealed record CartoonDrawing(CartoonPicture Inside, CartoonPicture Line, CartoonPicture? Shadow);

/// <summary>A drawn piece and the place in its picture on which it hangs.</summary>
/// <param name="Image">The picture.</param>
/// <param name="HangsX">That place, in pixels from the left. It can be outside of the picture.</param>
/// <param name="HangsY">The same from the top.</param>
internal sealed record CartoonPicture(Image Image, int HangsX, int HangsY)
{
    /// <summary>Lays another picture over this one, with both hanging on the same place. It must not be larger.</summary>
    public CartoonPicture Cover(CartoonPicture other)
    {
        Image both = new(Image.Width, Image.Height);

        for (int y = 0; y < both.Height; y++)
        {
            for (int x = 0; x < both.Width; x++)
            {
                (int otherX, int otherY) = (x - HangsX + other.HangsX, y - HangsY + other.HangsY);
                bool isInside = otherX >= 0 && otherX < other.Image.Width && otherY >= 0 && otherY < other.Image.Height;
                both.SetPixel(x, y, Mix(Image.GetPixel(x, y), isInside ? other.Image.GetPixel(otherX, otherY) : default));
            }
        }

        return this with { Image = both };
    }

    /// <summary>Gives the color of a pixel that covers another one, also when both are partly see-through.</summary>
    private static Color Mix(Color below, Color above)
    {
        float alpha = above.Alpha + (below.Alpha * (1f - above.Alpha));

        if (alpha <= 0f)
        {
            return below;
        }

        float share = above.Alpha / alpha;
        return new Color(
            float.Lerp(below.Red, above.Red, share), float.Lerp(below.Green, above.Green, share), float.Lerp(below.Blue, above.Blue, share), alpha);
    }

    /// <summary>
    /// Makes a picture smaller that has only one color. The place on which it hangs stays on a corner between pixels, so empty pixels are added where that
    /// needs them.
    /// </summary>
    /// <param name="times">How many times smaller it gets.</param>
    public CartoonPicture Shrink(int times)
    {
        int emptyLeft = FindMissing(-HangsX, times);
        int emptyTop = FindMissing(-HangsY, times);
        Image small = new((Image.Width + emptyLeft + times - 1) / times, (Image.Height + emptyTop + times - 1) / times);

        for (int y = 0; y < small.Height; y++)
        {
            for (int x = 0; x < small.Width; x++)
            {
                small.SetPixel(x, y, Image.GetPixel(0, 0) with { Alpha = FindAverageAlpha((x * times) - emptyLeft, (y * times) - emptyTop, times) });
            }
        }

        return new CartoonPicture(small, (HangsX + emptyLeft) / times, (HangsY + emptyTop) / times);
    }

    /// <summary>Gives how many pixels must be added in front of a place, so that it lies on a corner of the smaller picture.</summary>
    private static int FindMissing(int place, int times)
    {
        return ((place % times) + times) % times;
    }

    private float FindAverageAlpha(int left, int top, int size)
    {
        float sum = 0f;

        for (int y = Math.Max(top, 0); y < Math.Min(top + size, Image.Height); y++)
        {
            for (int x = Math.Max(left, 0); x < Math.Min(left + size, Image.Width); x++)
            {
                sum += Image.GetPixel(x, y).Alpha;
            }
        }

        return sum / (size * size);
    }

    /// <summary>Gives a picture of the same size in which only some of the pixels are left.</summary>
    /// <param name="isKept">Says whether a pixel stays, by its place from where the piece hangs. X counts to the right and Y down.</param>
    public CartoonPicture Keep(Func<int, int, bool> isKept)
    {
        Image kept = new(Image.Width, Image.Height);

        for (int y = 0; y < kept.Height; y++)
        {
            for (int x = 0; x < kept.Width; x++)
            {
                Color color = Image.GetPixel(x, y);
                kept.SetPixel(x, y, isKept(x - HangsX, y - HangsY) ? color : color with { Alpha = 0f });
            }
        }

        return this with { Image = kept };
    }

    /// <summary>Cuts off the empty edges.</summary>
    public CartoonPicture Crop()
    {
        (int left, int top, int width, int height) = ImageParts.FindFilled(Image) ?? throw new InvalidOperationException("Nothing is drawn in the picture.");
        return new CartoonPicture(ImageParts.Cut(Image, left, top, width, height), HangsX - left, HangsY - top);
    }
}
