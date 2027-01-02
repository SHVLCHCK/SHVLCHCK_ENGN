// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Walk.Results;

/// <summary>A part of a picture, where 0 is the left or top edge and 1 the right or bottom one.</summary>
internal readonly record struct CoveredPart(float Left, float Top, float Right, float Bottom);

/// <summary>Makes pictures small, and compares them.</summary>
internal static class SmallPicture
{
    /// <summary>A good picture is this wide. Each of its pixels is the average of 4 by 4 pixels of the window, so it still shows what changed.</summary>
    public const int Width = 320;

    /// <summary>A sketch is this wide. There is one for each button that is pressed, so they have to be tiny.</summary>
    public const int SketchWidth = 80;

    /// <summary>What the clock of the computer changes, so that it is different each time. The crowd writes how long its steps take.</summary>
    private static readonly Dictionary<string, CoveredPart> ChangedByClock = new()
    {
        ["spaces/the-crowd"] = new CoveredPart(0.1f, 0.88f, 0.9f, 1f),
    };

    /// <summary>How far each part of a color may be off, where 255 is the whole range.</summary>
    private const float LargestColorDifference = 10f / 255f;

    /// <summary>The part of the pixels that may be off by more, because graphics cards round the edges of shapes differently.</summary>
    private const double LargestPartOfOtherPixels = 0.0005;

    /// <summary>Makes the picture of a stop small, and covers what the clock changes there.</summary>
    public static Image MakeComparable(Image picture, string stopName)
    {
        return CoverClock(Shrink(picture, Width), stopName);
    }

    /// <summary>Makes a picture so small that it only says whether a button did something.</summary>
    public static Image Sketch(Image picture, string stopName)
    {
        return CoverClock(Shrink(picture, SketchWidth), stopName);
    }

    /// <summary>Puts pictures of one size below each other, so that all sketches of a stop are in one file.</summary>
    public static Image Stack(IReadOnlyList<Image> pictures)
    {
        Image stack = new(pictures[0].Width, pictures[0].Height * pictures.Count);

        for (int index = 0; index < pictures.Count; index++)
        {
            ReadOnlySpan<byte> pixels = pictures[index].Pixels;
            pixels.CopyTo(stack.Pixels[(index * pixels.Length)..]);
        }

        return stack;
    }

    /// <summary>Takes one picture out of a stack.</summary>
    /// <param name="stack">The stack.</param>
    /// <param name="index">The place of the picture, where 0 is the highest.</param>
    /// <param name="count">How many pictures the stack has.</param>
    public static Image TakeFrom(Image stack, int index, int count)
    {
        Image picture = new(stack.Width, stack.Height / count);
        stack.Pixels.Slice(index * picture.Pixels.Length, picture.Pixels.Length).CopyTo(picture.Pixels);
        return picture;
    }

    /// <summary>Makes a picture smaller. Each pixel becomes the average of those in its place.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="width">The new width. The height follows from it. A picture that is not wider stays as it is.</param>
    public static Image Shrink(Image picture, int width)
    {
        if (picture.Width <= width)
        {
            return picture;
        }

        Image small = new(width, Math.Max(1, (int)Math.Round((double)picture.Height * width / picture.Width)));

        for (int y = 0; y < small.Height; y++)
        {
            for (int x = 0; x < small.Width; x++)
            {
                small.SetPixel(x, y, FindAverage(
                    picture,
                    (x * picture.Width / small.Width, (x + 1) * picture.Width / small.Width),
                    (y * picture.Height / small.Height, (y + 1) * picture.Height / small.Height)));
            }
        }

        return small;
    }

    /// <summary>Gives a copy in which a part is black, such as one that the clock changes.</summary>
    public static Image Cover(Image picture, CoveredPart part)
    {
        Image covered = Image.FromPng(picture.ToPng(), "picture");

        for (int y = (int)(part.Top * picture.Height); y < part.Bottom * picture.Height; y++)
        {
            for (int x = (int)(part.Left * picture.Width); x < part.Right * picture.Width; x++)
            {
                covered.SetPixel(x, y, Color.Black);
            }
        }

        return covered;
    }

    /// <summary>Compares two pictures.</summary>
    /// <returns>Null when they match, or a sentence about the difference.</returns>
    public static string? DescribeDifference(Image good, Image now)
    {
        if (good.Width != now.Width || good.Height != now.Height)
        {
            return $"The picture is {now.Width} by {now.Height} pixels instead of {good.Width} by {good.Height}.";
        }

        double different = (double)CountOtherPixels(good, now) / (good.Width * good.Height);
        return different <= LargestPartOfOtherPixels ? null : $"The picture is different in {different:P1} of its area.";
    }

    private static Image CoverClock(Image picture, string stopName)
    {
        return ChangedByClock.TryGetValue(stopName, out CoveredPart part) ? Cover(picture, part) : picture;
    }

    private static int CountOtherPixels(Image good, Image now)
    {
        int count = 0;

        for (int y = 0; y < good.Height; y++)
        {
            for (int x = 0; x < good.Width; x++)
            {
                Color one = good.GetPixel(x, y);
                Color other = now.GetPixel(x, y);
                bool isClose = MathF.Abs(one.Red - other.Red) <= LargestColorDifference
                    && MathF.Abs(one.Green - other.Green) <= LargestColorDifference
                    && MathF.Abs(one.Blue - other.Blue) <= LargestColorDifference;
                count += isClose ? 0 : 1;
            }
        }

        return count;
    }

    /// <summary>Reads the bytes themselves, because a walk has millions of pixels.</summary>
    private static Color FindAverage(Image picture, (int From, int To) columns, (int From, int To) rows)
    {
        ReadOnlySpan<byte> pixels = picture.Pixels;
        int red = 0;
        int green = 0;
        int blue = 0;

        for (int y = rows.From; y < rows.To; y++)
        {
            for (int x = columns.From; x < columns.To; x++)
            {
                int start = ((y * picture.Width) + x) * Image.BytesPerPixel;
                red += pixels[start];
                green += pixels[start + 1];
                blue += pixels[start + 2];
            }
        }

        float count = (columns.To - columns.From) * (rows.To - rows.From) * 255f;
        return new Color(red / count, green / count, blue / count);
    }
}
