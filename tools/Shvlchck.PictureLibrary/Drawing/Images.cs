// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>A part of a picture.</summary>
/// <param name="X">The pixels from its left side.</param>
/// <param name="Y">The pixels from its top.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal readonly record struct ImageArea(int X, int Y, int Width, int Height);

/// <summary>What the library does with finished pictures: cut, cover, make smaller and larger, and lay beside each other.</summary>
internal static class Images
{
    /// <summary>The empty space between two pieces, so that a person can tell them apart.</summary>
    private const int Gap = 4;

    /// <summary>A sheet with several pieces gets about this wide.</summary>
    private const int SheetWidth = 512;

    /// <summary>The same for pictures that are drawn smooth, which are larger.</summary>
    private const int SmoothSheetWidth = 1024;

    /// <summary>So many pixels around a piece look like its edge in a sheet that is drawn smooth. Smaller copies of it mix what is beside each other.</summary>
    private const int SmoothEdge = 8;

    /// <summary>The pixels between two pictures in such a sheet.</summary>
    public const int SmoothGap = 2 * SmoothEdge;

    /// <summary>Cuts a part out of a picture.</summary>
    public static Image Cut(Image image, ImageArea area)
    {
        Image part = new(area.Width, area.Height);

        for (int y = 0; y < area.Height; y++)
        {
            for (int x = 0; x < area.Width; x++)
            {
                part.SetPixel(x, y, image.GetPixel(area.X + x, area.Y + y));
            }
        }

        return part;
    }

    /// <summary>Cuts away what is empty on all four sides.</summary>
    public static Image Trim(Image image)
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

        return right < 0 ? image : Cut(image, new ImageArea(left, top, right - left + 1, bottom - top + 1));
    }

    /// <summary>Lays a picture over another one. What is empty in it stays as it was, and what is partly see-through is mixed.</summary>
    /// <param name="below">The picture that changes.</param>
    /// <param name="above">The picture that covers it.</param>
    /// <param name="left">How far from its left side.</param>
    /// <param name="top">How far from its top.</param>
    public static void Cover(Image below, Image above, int left, int top)
    {
        for (int y = Math.Max(0, -top); y < Math.Min(above.Height, below.Height - top); y++)
        {
            for (int x = Math.Max(0, -left); x < Math.Min(above.Width, below.Width - left); x++)
            {
                if (above.GetPixel(x, y) is { Alpha: > 0f } color)
                {
                    below.SetPixel(left + x, top + y, Lay(below.GetPixel(left + x, top + y), color));
                }
            }
        }
    }

    /// <summary>Lays pictures beside each other, and begins a new row when one is full. A single one stays as it is.</summary>
    /// <returns>The sheet, and where each picture is in it.</returns>
    public static (Image Sheet, IReadOnlyList<ImageArea> Areas) Lay(IReadOnlyList<Image> pictures, int width = SheetWidth)
    {
        return Lay(pictures, width, Gap);
    }

    /// <summary>Lays pictures beside each other that a game draws smooth, such as cartoons, with enough space around each of them.</summary>
    /// <param name="pictures">The pictures.</param>
    /// <param name="joinOthers">
    /// Whether they join others at their edges, as fences and grounds do. Their edge then goes on a little in the space around them, so that no seam shows.
    /// </param>
    /// <returns>The sheet, and where each picture is in it.</returns>
    public static (Image Sheet, IReadOnlyList<ImageArea> Areas) LaySmooth(IReadOnlyList<Image> pictures, bool joinOthers)
    {
        (Image laid, IReadOnlyList<ImageArea> places) = Lay(pictures, SmoothSheetWidth, SmoothGap);
        Image sheet = new(laid.Width + (2 * SmoothEdge), laid.Height + (2 * SmoothEdge));
        Copy(laid, sheet, SmoothEdge, SmoothEdge);
        ImageArea[] areas = [.. places.Select(place => place with { X = place.X + SmoothEdge, Y = place.Y + SmoothEdge })];

        if (joinOthers)
        {
            foreach (ImageArea area in areas)
            {
                RepeatEdge(sheet, area);
            }
        }

        return (sheet, areas);
    }

    /// <summary>Makes room between patterns that are beside each other in a picture that is drawn smooth.</summary>
    /// <param name="image">The patterns. All are equally wide.</param>
    /// <param name="columns">How many there are.</param>
    public static Image SetApart(Image image, int columns)
    {
        int width = image.Width / columns;
        Image apart = new(image.Width + ((columns - 1) * SmoothGap), image.Height);
        ImageArea[] areas = [.. Enumerable.Range(0, columns).Select(column => new ImageArea(column * (width + SmoothGap), 0, width, image.Height))];

        foreach ((ImageArea area, int column) in areas.Select((area, column) => (area, column)))
        {
            Copy(Cut(image, new ImageArea(column * width, 0, width, image.Height)), apart, area.X, area.Y);
        }

        foreach (ImageArea area in areas)
        {
            RepeatEdge(apart, area);
        }

        return apart;
    }

    private static (Image Sheet, IReadOnlyList<ImageArea> Areas) Lay(IReadOnlyList<Image> pictures, int width, int gap)
    {
        List<ImageArea> areas = [];
        (int nextX, int rowTop, int rowBottom) = (0, 0, 0);

        foreach (Image picture in pictures)
        {
            if (nextX > 0 && nextX + picture.Width > width)
            {
                (nextX, rowTop) = (0, rowBottom + gap);
            }

            areas.Add(new ImageArea(nextX, rowTop, picture.Width, picture.Height));
            nextX += picture.Width + gap;
            rowBottom = Math.Max(rowBottom, rowTop + picture.Height);
        }

        Image sheet = new(areas.Max(area => area.X + area.Width), rowBottom);

        // What is empty is copied too, because its hidden color shows at the edges of a picture that a game makes larger.
        foreach ((Image picture, ImageArea area) in pictures.Zip(areas))
        {
            Copy(picture, sheet, area.X, area.Y);
        }

        return (sheet, areas);
    }

    /// <summary>Makes every pixel a square of several, so that pixel art stays sharp.</summary>
    public static Image Enlarge(Image image, int times)
    {
        Image larger = new(image.Width * times, image.Height * times);

        for (int y = 0; y < larger.Height; y++)
        {
            for (int x = 0; x < larger.Width; x++)
            {
                larger.SetPixel(x, y, image.GetPixel(x / times, y / times));
            }
        }

        return larger;
    }

    /// <summary>Makes one pixel out of a square of several. Each counts as much as it can be seen.</summary>
    public static Image Shrink(Image image, int times)
    {
        Image smaller = new((image.Width + times - 1) / times, (image.Height + times - 1) / times);

        for (int y = 0; y < smaller.Height; y++)
        {
            for (int x = 0; x < smaller.Width; x++)
            {
                smaller.SetPixel(x, y, Mix(image, new ImageArea(x * times, y * times, times, times)));
            }
        }

        return smaller;
    }

    private static void RepeatEdge(Image sheet, ImageArea area)
    {
        (int right, int bottom) = (area.X + area.Width - 1, area.Y + area.Height - 1);

        for (int y = Math.Max(area.Y - SmoothEdge, 0); y < Math.Min(bottom + 1 + SmoothEdge, sheet.Height); y++)
        {
            for (int x = Math.Max(area.X - SmoothEdge, 0); x < Math.Min(right + 1 + SmoothEdge, sheet.Width); x++)
            {
                sheet.SetPixel(x, y, sheet.GetPixel(Math.Clamp(x, area.X, right), Math.Clamp(y, area.Y, bottom)));
            }
        }
    }

    /// <summary>Gives the color of a pixel that covers another one.</summary>
    private static Color Lay(Color below, Color above)
    {
        float alpha = above.Alpha + (below.Alpha * (1f - above.Alpha));
        float share = above.Alpha / alpha;
        return share >= 1f
            ? above
            : new Color(
                float.Lerp(below.Red, above.Red, share), float.Lerp(below.Green, above.Green, share), float.Lerp(below.Blue, above.Blue, share), alpha);
    }

    private static void Copy(Image from, Image to, int left, int top)
    {
        for (int y = 0; y < from.Height; y++)
        {
            for (int x = 0; x < from.Width; x++)
            {
                to.SetPixel(left + x, top + y, from.GetPixel(x, y));
            }
        }
    }

    private static Color Mix(Image image, ImageArea area)
    {
        (float red, float green, float blue, float alpha) = (0f, 0f, 0f, 0f);

        for (int y = area.Y; y < Math.Min(image.Height, area.Y + area.Height); y++)
        {
            for (int x = area.X; x < Math.Min(image.Width, area.X + area.Width); x++)
            {
                Color color = image.GetPixel(x, y);
                red += color.Red * color.Alpha;
                green += color.Green * color.Alpha;
                blue += color.Blue * color.Alpha;
                alpha += color.Alpha;
            }
        }

        return alpha > 0f ? new Color(red / alpha, green / alpha, blue / alpha, alpha / (area.Width * area.Height)) : default;
    }
}
