// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Areas side by side, and where the controls go in them.</content>
public sealed partial class ToolScreen
{
    /// <summary>What an area leaves for the others when there is little room, in units.</summary>
    private const float RoomForOthers = 120f;

    /// <summary>How far an arrow key moves a border, in units.</summary>
    private const float BorderStep = 10f;

    /// <summary>How far one notch of the mouse wheel scrolls, in units.</summary>
    private const float WheelStep = 60f;

    private readonly Dictionary<string, Region> areas = new(StringComparer.Ordinal);
    private readonly List<Region> regions = [];

    /// <summary>The numbers of the groups of names that are begun. Each goes into the numbers of the controls in it.</summary>
    private readonly List<uint> scopes = [];

    /// <summary>Whether each part that was begun with BeginDisabled is really disabled.</summary>
    private readonly Stack<bool> disabledParts = new();

    /// <summary>The distance between the mouse and the size of the area whose border it holds, in pixels.</summary>
    private float borderGrab;

    /// <summary>
    /// Begins an area on one side of the room that is still free. All controls until <see cref="EndArea"/> are in it, below each other.
    /// </summary>
    /// <remarks>
    /// An area in another one divides that one, below the controls that it already has. When the window is small, an area shrinks but keeps
    /// its wanted size for later.
    /// </remarks>
    /// <param name="name">Its name, which no other area has. It is not shown.</param>
    /// <param name="side">On which side of the free room it is.</param>
    /// <param name="size">
    /// Its width on the left and right, or its height at the top and bottom, in units. The player can then change it. It does not count for
    /// <see cref="AreaSide.Rest"/>.
    /// </param>
    /// <param name="leastSize">How small the player can make it, in units.</param>
    /// <param name="options">What is different about it.</param>
    /// <returns>Where it is, in pixels, such as for a picture that the program draws in it.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the name is used twice.
    /// </exception>
    public ScreenArea BeginArea(
        string name, AreaSide side, float size = 0f, float leastSize = 80f, AreaOptions options = AreaOptions.None)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        NumberCheck.ThrowIfBelowZero(size, nameof(size));
        NumberCheck.ThrowIfBelowZero(leastSize, nameof(leastSize));
        Region parent = Current;

        if (!areas.TryGetValue(name, out Region? area))
        {
            area = new Region(ControlName.Hash(name, 0), name);
            areas.Add(name, area);
        }

        if (!usedIds.Add(area.Id))
        {
            throw new ShvlchckException(PanelsErrorCodes.SameNameTwice, $"Two areas are called '{name}'. Give each one a name of its own.");
        }

        area.Size ??= size;
        area.FirstSize = size;
        area.LeastSize = leastSize;
        area.Side = side;
        area.Options = options;

        ScreenArea outer = side == AreaSide.Rest ? parent.Cut(side, 0f) : CutFromSide(parent, area);
        BeginRegion(area, outer, Has(options, AreaOptions.NoPadding) ? 0 : Look.AreaPadding);

        if (!Has(options, AreaOptions.SeeThrough))
        {
            painter.AddBox(outer, Style.Colors.Background);
        }

        return area.View;
    }

    /// <summary>Ends the area that was begun last.</summary>
    /// <exception cref="ShvlchckException">
    /// Thrown when no area was begun.
    /// </exception>
    public void EndArea()
    {
        if (regions.Count < 2)
        {
            throw new ShvlchckException(PanelsErrorCodes.WrongOrder, "EndArea was called more often than BeginArea.");
        }

        Region area = Current;
        EndRegion();

        if (area.Side != AreaSide.Rest)
        {
            RunBorder(area);
        }
    }

    /// <summary>Gets the size that an area has or wants, such as for saving it with the settings of the program.</summary>
    /// <param name="name">The name of the area.</param>
    /// <returns>The size in units, or null when the area was never there.</returns>
    public float? GetAreaSize(string name)
    {
        return areas.TryGetValue(name, out Region? area) ? area.Size : null;
    }

    /// <summary>Changes the size of an area, such as to one that was saved.</summary>
    /// <param name="name">The name of the area.</param>
    /// <param name="size">The size in units.</param>
    public void SetAreaSize(string name, float size)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        NumberCheck.ThrowIfBelowZero(size, nameof(size));

        if (!areas.TryGetValue(name, out Region? area))
        {
            area = new Region(ControlName.Hash(name, 0), name);
            areas.Add(name, area);
        }

        area.Size = size;
    }

    /// <summary>Puts the next control beside the last one, and not below it.</summary>
    public void SameLine()
    {
        Current.StayInLine();
    }

    /// <summary>Lets the next control stand further to the right, such as to put a line into the middle.</summary>
    /// <param name="width">How far, in units. Zero or less changes nothing.</param>
    public void Indent(float width)
    {
        Current.Indent(MathF.Max(0f, Look.ToPixels(width)));
    }

    /// <summary>
    /// Gives the name beside the next control a width of its own, in units, so that several controls of one line can have names that line up
    /// with those of other lines.
    /// </summary>
    /// <param name="width">The width of the name with the gap after it.</param>
    public void SetNextNameWidth(float width)
    {
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        nextNameWidth = Look.ToPixels(width);
    }

    /// <summary>Gives the next control a width of its own, in units. Without it, fields and sliders take the whole line.</summary>
    /// <param name="width">The width, with the name of the control.</param>
    public void SetNextWidth(float width)
    {
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        nextWidth = Look.ToPixels(width);
    }

    /// <summary>
    /// Leaves room at the right of the next control that has its name beside it, such as for a button that <see cref="SameLine"/> then
    /// puts there. The name stays as wide as in the other lines, so that a form stays straight.
    /// </summary>
    /// <param name="width">How wide the control beside it is, in units. The space between the two comes on top.</param>
    public void LeaveRoomRight(float width)
    {
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        nextRoomRight = Look.ToPixels(width) + Look.Spacing;
    }

    /// <summary>Gets how wide the next control can be, in units.</summary>
    /// <returns>The width.</returns>
    public float GetFreeWidth()
    {
        return Current.GetRoom() / Look.Scale;
    }

    /// <summary>Gets how much room there is below the last control, in units.</summary>
    /// <returns>The height, which is 0 in an area that scrolls.</returns>
    public float GetFreeHeight()
    {
        return Current.Free.Height / Look.Scale;
    }

    /// <summary>Leaves some room empty before the next control.</summary>
    /// <param name="height">The height in units.</param>
    public void Space(float height)
    {
        NumberCheck.ThrowIfBelowZero(height, nameof(height));
        Current.Skip(Look.ToPixels(height));
    }

    /// <summary>
    /// Begins a group in which the names of controls may be the same as elsewhere, such as for one thing of a list that has a button for
    /// each.
    /// </summary>
    /// <param name="number">The number of the thing.</param>
    public void BeginNames(int number)
    {
        scopes.Add(ControlName.Combine(FindScope(), unchecked((uint)number)));
    }

    /// <summary>Ends the group of names that was begun last.</summary>
    /// <exception cref="ShvlchckException">
    /// Thrown when none was begun.
    /// </exception>
    public void EndNames()
    {
        if (scopes.Count == 0)
        {
            throw new ShvlchckException(PanelsErrorCodes.WrongOrder, "EndNames was called more often than BeginNames.");
        }

        scopes.RemoveAt(scopes.Count - 1);
    }

    /// <summary>Begins a part whose controls are pale and cannot be used.</summary>
    /// <param name="isDisabled">False to let them be used after all, so that no <c>if</c> is needed around it.</param>
    public void BeginDisabled(bool isDisabled = true)
    {

        disabledParts.Push(isDisabled);
        disabledDepth += isDisabled ? 1 : 0;
        painter.Strength = disabledDepth > 0 ? Style.Colors.DisabledStrength : 1f;
    }

    /// <summary>Ends the part that was begun last.</summary>
    /// <exception cref="ShvlchckException">
    /// Thrown when none was begun.
    /// </exception>
    public void EndDisabled()
    {
        if (!disabledParts.TryPop(out bool wasDisabled))
        {
            throw new ShvlchckException(PanelsErrorCodes.WrongOrder, "EndDisabled was called more often than BeginDisabled.");
        }

        disabledDepth -= wasDisabled ? 1 : 0;
        painter.Strength = disabledDepth > 0 ? Style.Colors.DisabledStrength : 1f;
    }

    /// <summary>Enum.HasFlag would make garbage in a debug build.</summary>
    private static bool Has(AreaOptions options, AreaOptions wanted)
    {
        return (options & wanted) != 0;
    }

    private uint FindScope()
    {
        return scopes.Count > 0 ? scopes[^1] : Current.Id;
    }

    /// <summary>Gives the number of a control, which depends on its name, its area and the group of names.</summary>
    private uint FindId(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return ControlName.Hash(name, ControlName.Combine(FindScope(), Current.Id));
    }

    /// <summary>Gives the part of a name that can be seen.</summary>
    private string FindShownName(string name)
    {
        if (!name.Contains(ControlName.HiddenStart, StringComparison.Ordinal))
        {
            return name;
        }

        if (!shownNames.TryGetValue(name, out string? shown))
        {
            shown = ControlName.GetShown(name);
            shownNames.Add(name, shown);
        }

        return shown;
    }

    /// <summary>Takes the width of the next control in pixels. It counts only once.</summary>
    private float TakeWidth(float? usual = null)
    {
        float width = nextWidth ?? usual ?? Current.GetRoom();
        nextWidth = null;
        return MathF.Round(width);
    }

    private ScreenArea CutFromSide(Region parent, Region area)
    {
        bool isUpright = area.Side is AreaSide.Left or AreaSide.Right;
        float room = isUpright ? parent.Free.Width : parent.Free.Height;
        int border = Has(area.Options, AreaOptions.FixedSize) ? Look.Shapes.Sizes.LineWidth : Look.BorderWidth;

        // In a tiny window, the others get at least half of the room.
        float forOthers = Math.Min(room / 2f, Look.ToPixels(RoomForOthers));
        area.MostSize = MathF.Floor(Math.Max(0f, room - forOthers - border));
        float size = Math.Min(Look.ToPixels(area.Size ?? 0f), area.MostSize);
        ScreenArea both = parent.Cut(area.Side, Math.Min(room, size + border));

        (ScreenArea outer, area.Border) = area.Side switch
        {
            AreaSide.Left => (both with { Width = size }, both with { Left = both.Left + size, Width = border }),
            AreaSide.Right => (both with { Left = both.Right - size, Width = size }, both with { Width = border }),
            AreaSide.Top => (both with { Height = size }, both with { Top = both.Top + size, Height = border }),
            _ => (both with { Top = both.Bottom - size, Height = size }, both with { Height = border }),
        };
        return outer;
    }

    private void BeginRegion(Region region, ScreenArea outer, int padding)
    {
        ScreenArea around = regions.Count > 0 ? painter.Clip : screenArea;
        region.Begin(outer, around, padding, Look.Spacing, Look.ScrollBarWidth);
        regions.Add(region);
        painter.Clip = outer.Intersect(around);
    }

    private void EndRegion()
    {
        Region region = Current;
        region.Scroller.Fit(region.ContentHeight, region.Outer.Height);

        if (region.Wanted is (float top, float bottom))
        {
            region.Scroller.Reveal(top, bottom, region.Outer.Height);
            region.Wanted = null;
        }

        painter.Clip = region.Outer.Intersect(regions.Count > 1 ? regions[^2].View : screenArea);
        RunScroller(region.Scroller, ControlName.Combine(region.Id, 1), region.Outer, region.ContentHeight);
        regions.RemoveAt(regions.Count - 1);
        painter.Clip = Current.View;
    }

    /// <summary>Scrolls with the wheel and the bar on the right side.</summary>
    private void RunScroller(Scroller scroller, uint id, ScreenArea view, float contentHeight)
    {
        if (!scroller.IsShown)
        {
            return;
        }

        if (wheelTurn != 0f && layer == topLayer && view.Intersect(painter.Clip).Contains(mouse))
        {
            scroller.MoveTo(scroller.Position - (wheelTurn * WheelStep * Look.Scale));
            wheelTurn = 0f;
        }

        ScreenArea track = ScreenArea.FromSides(view.Right - Look.ScrollBarWidth, view.Top, view.Right, view.Bottom);
        float height = MathF.Round(Math.Max(Math.Min(track.Height, 2f * track.Width), track.Height * view.Height / contentHeight));
        float room = track.Height - height;
        float hidden = Math.Max(1f, contentHeight - view.Height);
        Touch touch = AddControl(id, "scroll bar", ControlKind.ScrollBar, track);
        float top = track.Top + MathF.Round(room * scroller.Position / hidden);

        if (touch.WasPressed)
        {
            bool isOnHandle = mouse.Y >= top && mouse.Y < top + height;
            scroller.GrabbedAt = isOnHandle ? mouse.Y - top : height / 2f;
        }

        if (touch.IsHeld && room > 0f)
        {
            scroller.MoveTo((mouse.Y - scroller.GrabbedAt - track.Top) / room * hidden);
            top = track.Top + MathF.Round(room * scroller.Position / hidden);
        }

        int inset = Math.Max(1, Look.ToPixels(2f));
        ScreenArea handle = new(track.Left + inset, top, Math.Max(1f, track.Width - (2 * inset)), height);
        painter.AddRoundBox(handle, FindFill(touch, Style.Colors.Line));
    }

    /// <summary>Lets the player drag the border of an area, or move it with the arrow keys.</summary>
    private void RunBorder(Region area)
    {
        bool isUpright = area.Side is AreaSide.Left or AreaSide.Right;
        int line = Look.Shapes.Sizes.LineWidth;
        ScreenArea border = area.Border;
        ScreenArea shown = isUpright
            ? new ScreenArea(MathF.Floor(border.Center.X - (line / 2f)), border.Top, line, border.Height)
            : new ScreenArea(border.Left, MathF.Floor(border.Center.Y - (line / 2f)), border.Width, line);

        if (Has(area.Options, AreaOptions.FixedSize))
        {
            painter.AddBox(shown, Has(area.Options, AreaOptions.NoLine) ? Style.Colors.Background : Style.Colors.Line);
            return;
        }

        painter.AddBox(border, Style.Colors.Background);
        Touch touch = AddControl(ControlName.Combine(area.Id, 2), area.BorderName, ControlKind.Border, border);
        DragBorder(area, touch, isUpright);
        bool isLit = touch.IsHovered || touch.IsHeld || (touch.HasFocus && isFocusShown);
        int thick = Look.Shapes.Sizes.FocusWidth;
        ScreenArea lit = isUpright
            ? shown with { Left = MathF.Floor(border.Center.X - (thick / 2f)), Width = thick }
            : shown with { Top = MathF.Floor(border.Center.Y - (thick / 2f)), Height = thick };
        painter.AddBox(isLit ? lit : shown, isLit ? Style.Colors.Focus : Style.Colors.Line);
    }

    private void DragBorder(Region area, in Touch touch, bool isUpright)
    {
        float outward = area.Side is AreaSide.Left or AreaSide.Top ? 1f : -1f;
        float place = isUpright ? mouse.X : mouse.Y;
        float shownSize = isUpright ? area.Outer.Width : area.Outer.Height;

        if (touch.WasPressed)
        {
            borderGrab = place - (outward * shownSize);
        }

        float? wanted = null;

        if (touch.WasDoubleClicked)
        {
            area.Size = area.FirstSize;
            heldId = 0;
        }
        else if (touch.IsHeld)
        {
            wanted = (place - borderGrab) * outward / Look.Scale;
        }
        else if (touch.HasFocus)
        {
            float steps = TakeSteps(isUpright ? EditingKey.Left : EditingKey.Up, isUpright ? EditingKey.Right : EditingKey.Down);
            wanted = steps == 0f ? null : (shownSize / Look.Scale) + (steps * outward * BorderStep);
        }

        if (wanted is float size)
        {
            float most = area.MostSize / Look.Scale;
            area.Size = Math.Clamp(size, Math.Min(area.LeastSize, most), most);
        }
    }

    /// <summary>
    /// Scrolls the current area just as far as needed to show a place in it, such as a line of an own control. It counts from the next step on.
    /// Call it once when something is chosen. In every step, the player could not scroll away.
    /// </summary>
    /// <param name="place">The place on the screen, in pixels, as it is now.</param>
    public void ScrollTo(ScreenArea place)
    {
        float top = place.Top - (Current.Outer.Top - Current.Scroller.Position);
        Current.Wanted = (top, top + place.Height);
    }

    /// <summary>Scrolls every area around a control so that it can be seen.</summary>
    private void Reveal(ScreenArea control)
    {
        revealId = 0;
        Region region = Current;
        int space = Look.Spacing;
        float top = control.Top - (region.Outer.Top - region.Scroller.Position);
        region.Scroller.Reveal(top - space, top + control.Height + space, region.Outer.Height);
    }
}
