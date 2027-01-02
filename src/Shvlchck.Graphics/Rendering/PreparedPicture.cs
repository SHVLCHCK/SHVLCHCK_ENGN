// 270101_code
// 270101_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>
/// A picture with its smaller copies, in the form in which the graphics card takes them. Making one needs no graphics card, so it can
/// happen on another thread.
/// </summary>
internal sealed class PreparedPicture
{
    private PreparedPicture(int width, int height, bool isSeeThrough, PackedColor[][] levels)
    {
        Width = width;
        Height = height;
        IsSeeThrough = isSeeThrough;
        Levels = levels;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>True when at least one pixel is not solid.</summary>
    public bool IsSeeThrough { get; }

    /// <summary>The whole picture and then each smaller copy, with colors that are scaled by their alpha.</summary>
    public IReadOnlyList<PackedColor[]> Levels { get; }

    public int SmallerCopies => Levels.Count - 1;

    /// <param name="image">The picture.</param>
    /// <param name="smallerCopies">How many smaller copies to make. There are never more than it takes to get to a single pixel.</param>
    public static PreparedPicture From(Image image, int smallerCopies)
    {
        int copies = Math.Min(smallerCopies, SmallerCopy.CountPossible(image.Width, image.Height));
        PackedColor[][] levels = new PackedColor[copies + 1][];
        levels[0] = Premultiply(MemoryMarshal.Cast<byte, PackedColor>(image.Pixels));
        int width = image.Width;
        int height = image.Height;

        for (int level = 1; level <= copies; level++)
        {
            levels[level] = SmallerCopy.Create(levels[level - 1], width, height);
            width = SmallerCopy.Halve(width);
            height = SmallerCopy.Halve(height);
        }

        return new PreparedPicture(image.Width, image.Height, FindWhetherSeeThrough(levels[0]), levels);
    }

    private static PackedColor[] Premultiply(ReadOnlySpan<PackedColor> source)
    {
        PackedColor[] pixels = new PackedColor[source.Length];

        for (int index = 0; index < source.Length; index++)
        {
            pixels[index] = source[index].Premultiply();
        }

        return pixels;
    }

    private static bool FindWhetherSeeThrough(ReadOnlySpan<PackedColor> pixels)
    {
        foreach (PackedColor pixel in pixels)
        {
            if (pixel.Alpha < byte.MaxValue)
            {
                return true;
            }
        }

        return false;
    }
}
