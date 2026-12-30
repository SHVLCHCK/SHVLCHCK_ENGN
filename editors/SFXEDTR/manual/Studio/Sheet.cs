// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A picture of the window, on which one marks what the text of the manual is about.</summary>
internal sealed class Sheet(Pixels pixels)
{
    private int markCount;

    public Pixels Pixels => pixels;

    /// <summary>Frames an area and gives it the next number.</summary>
    public Sheet Mark(ScreenArea area)
    {
        ScreenArea around = Widen(area, 3f);
        Brush.DrawFrame(pixels, around);

        // The number sits on the upper left corner, or inside the window when the corner is at its edge.
        const float Half = (Brush.BadgeSize / 2f) + 2f;
        Vector2 place = new(MathF.Max(Half, around.Left), MathF.Max(Half, around.Top));
        Brush.DrawBadge(pixels, ++markCount, place);
        return this;
    }

    /// <summary>Puts the next number onto a place, for what a frame would hide.</summary>
    public Sheet Point(Vector2 place)
    {
        Brush.DrawBadge(pixels, ++markCount, place);
        return this;
    }

    public Sheet Frame(ScreenArea area)
    {
        Brush.DrawFrame(pixels, Widen(area, 3f));
        return this;
    }

    /// <summary>Gives a part of the picture, with a little of what is around it.</summary>
    public Pixels Cut(ScreenArea area, float around = 0f)
    {
        return pixels.Cut(ToCutout(Widen(area, around)));
    }

    /// <summary>Puts pictures of the same size side by side, in rows.</summary>
    public static Pixels Arrange(IReadOnlyList<Pixels> pictures, int columns)
    {
        const int Gap = 6;
        int rows = (pictures.Count + columns - 1) / columns;
        (int width, int height) = (pictures[0].Width, pictures[0].Height);
        Pixels all = new((columns * (width + Gap)) - Gap, (rows * (height + Gap)) - Gap);

        for (int index = 0; index < pictures.Count; index++)
        {
            all.Paste(pictures[index], index % columns * (width + Gap), index / columns * (height + Gap));
        }

        return all;
    }

    public static ScreenArea Widen(ScreenArea area, float around)
    {
        return new ScreenArea(area.Left - around, area.Top - around, area.Width + (2f * around), area.Height + (2f * around));
    }

    public static Cutout ToCutout(ScreenArea area)
    {
        int left = Math.Max(0, (int)MathF.Round(area.Left));
        int top = Math.Max(0, (int)MathF.Round(area.Top));
        return new Cutout(left, top, (int)MathF.Round(area.Right) - left, (int)MathF.Round(area.Bottom) - top);
    }
}
