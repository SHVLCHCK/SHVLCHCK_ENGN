// 261230_code
// 261230_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>
/// An area of the screen, and the place in it where the next control goes. Controls go below each other, or beside each other when the
/// program says so.
/// </summary>
internal sealed class Region(uint id, string name)
{
    private float lineTop;
    private float lineBottom;
    private float lineRight;
    private bool staysInLine;
    private bool hasContent;
    private float indent;

    public uint Id { get; } = id;

    public string Name { get; } = name;

    /// <summary>What its border is called for tests and scripts.</summary>
    public string BorderName { get; } = name + " border";

    /// <summary>Everything that belongs to the area, with the scroll bar.</summary>
    public ScreenArea Outer { get; private set; }

    /// <summary>What can be seen of its contents.</summary>
    public ScreenArea View { get; private set; }

    /// <summary>The room that is still free. It moves up when the area is scrolled.</summary>
    public ScreenArea Free { get; private set; }

    /// <summary>How the area is scrolled.</summary>
    public Scroller Scroller { get; } = new();

    /// <summary>What the program wants to be seen, as distances from the top of the contents, or null for nothing.</summary>
    public (float Top, float Bottom)? Wanted { get; set; }

    /// <summary>The size that the player or the program gave it, in units, or null before it was there the first time.</summary>
    public float? Size { get; set; }

    /// <summary>The space between its side and its contents, in pixels.</summary>
    public int Padding { get; private set; }

    /// <summary>The distance between two controls, in pixels.</summary>
    public int Spacing { get; private set; }

    public AreaSide Side { get; set; }

    public AreaOptions Options { get; set; }

    /// <summary>The size that a double click on the border gives back, in units.</summary>
    public float FirstSize { get; set; }

    /// <summary>The smallest size that the border can be dragged to, in units.</summary>
    public float LeastSize { get; set; }

    /// <summary>The largest size that leaves some room for the rest, in pixels.</summary>
    public float MostSize { get; set; }

    /// <summary>The strip between this area and the next one.</summary>
    public ScreenArea Border { get; set; }

    /// <summary>Whether a control is in it already.</summary>
    public bool HasContent => hasContent;

    /// <summary>How high its contents are with the space around them, in pixels.</summary>
    public float ContentHeight => lineBottom - (View.Top - Scroller.Position) + Padding;

    /// <summary>Starts at the top left corner.</summary>
    public void Begin(ScreenArea outer, ScreenArea parentView, int padding, int spacing, int scrollBarWidth)
    {
        Outer = outer;
        Padding = padding;
        Spacing = spacing;
        ScreenArea inner = Scroller.IsShown ? outer with { Width = Math.Max(0f, outer.Width - scrollBarWidth) } : outer;
        View = inner.Intersect(parentView);
        ScreenArea content = inner.Shrink(padding);
        Free = content with { Top = content.Top - Scroller.Position };
        lineTop = lineBottom = Free.Top;
        lineRight = Free.Left;
        staysInLine = false;
        hasContent = false;
        indent = 0f;
    }

    /// <summary>Lets the next control stand this many pixels further to the right.</summary>
    public void Indent(float width)
    {
        indent = width;
    }

    /// <summary>Lets the next control stand beside the last one.</summary>
    public void StayInLine()
    {
        staysInLine = true;
    }

    /// <summary>How wide the next control can be.</summary>
    public float GetRoom()
    {
        return Math.Max(0f, Free.Right - FindNextLeft());
    }

    /// <summary>Takes the place for a text. Beside a control, it is in the middle of its height.</summary>
    public ScreenArea Place(float width, float height, float controlHeight)
    {
        bool isBesideControl = staysInLine && lineBottom - lineTop >= controlHeight && height < controlHeight;

        if (!isBesideControl)
        {
            return Place(width, height);
        }

        ScreenArea place = Place(width, controlHeight);
        return place with { Top = MathF.Floor(place.Center.Y - (height / 2f)), Height = height };
    }

    /// <summary>Takes the place for the next control.</summary>
    public ScreenArea Place(float width, float height)
    {
        float left = FindNextLeft();
        float top = staysInLine ? lineTop : Free.Top;
        lineTop = top;
        lineBottom = staysInLine ? Math.Max(lineBottom, top + height) : top + height;
        lineRight = left + width;
        staysInLine = false;
        hasContent = true;
        indent = 0f;
        MoveTop(lineBottom + Spacing);
        return new ScreenArea(left, top, width, height);
    }

    /// <summary>Leaves some room empty.</summary>
    public void Skip(float height)
    {
        MoveTop(Free.Top + height);
    }

    /// <summary>Takes a strip from one side of the free room, or all of it.</summary>
    public ScreenArea Cut(AreaSide side, float size)
    {
        ScreenArea free = Free;

        switch (side)
        {
            case AreaSide.Left:
                Free = ScreenArea.FromSides(free.Left + size, free.Top, free.Right, free.Bottom);
                lineRight = Free.Left;
                return free with { Width = size };
            case AreaSide.Right:
                Free = free with { Width = free.Width - size };
                return free with { Left = free.Right - size, Width = size };
            case AreaSide.Top:
                MoveTop(free.Top + size);
                return free with { Height = size };
            case AreaSide.Bottom:
                Free = free with { Height = free.Height - size };
                return free with { Top = free.Bottom - size, Height = size };
            default:
                MoveTop(free.Bottom);
                return free;
        }
    }

    private float FindNextLeft()
    {
        return (staysInLine ? lineRight + Spacing : Free.Left) + indent;
    }

    private void MoveTop(float top)
    {
        // An area that scrolls has more contents than room, so nothing may become smaller than nothing.
        Free = Free with { Top = top, Height = Math.Max(0f, Free.Bottom - top) };
    }
}

/// <summary>How far something is scrolled, in pixels.</summary>
internal sealed class Scroller
{
    /// <summary>How many pixels of the contents are above what can be seen. It is always a whole number.</summary>
    public float Position { get; private set; }

    /// <summary>Whether there is more than fits, so that the bar is needed.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Where on the bar the mouse took hold of it.</summary>
    public float GrabbedAt { get; set; }

    private float Most { get; set; }

    /// <summary>Learns how much there is. What is scrolled too far goes back.</summary>
    public void Fit(float contentHeight, float viewHeight)
    {
        Most = MathF.Max(0f, MathF.Ceiling(contentHeight - viewHeight));
        IsShown = Most > 0f;
        MoveTo(Position);
    }

    public void MoveTo(float position)
    {
        Position = MathF.Round(Math.Clamp(position, 0f, Most));
    }

    /// <summary>Scrolls just as far as needed to see something.</summary>
    /// <param name="top">Its distance from the top of the contents.</param>
    /// <param name="bottom">The distance of its lower side.</param>
    /// <param name="viewHeight">How much can be seen at once.</param>
    public void Reveal(float top, float bottom, float viewHeight)
    {
        if (top < Position)
        {
            MoveTo(top);
        }
        else if (bottom > Position + viewHeight)
        {
            MoveTo(Math.Min(top, bottom - viewHeight));
        }
    }
}
