// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Texts, buttons, check boxes and tabs, and controls that the program draws itself.</content>
public sealed partial class ToolScreen
{
    /// <summary>Shows a heading. There is some room above it when it is not the first thing in its area.</summary>
    /// <param name="text">The words. A long text goes on in the next line.</param>
    public void Heading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Current.HasContent)
        {
            Current.Skip(Look.Spacing);
        }

        AddWrappedText(text, Style.Colors.Text, Lettering.Heading);
    }

    /// <summary>Finds out how much room a heading needs, such as to put it into the middle with <see cref="Indent"/>.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The size in pixels, on one line.</returns>
    public Vector2 MeasureHeading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Look.MeasureWrapped(text, float.MaxValue, Lettering.Heading);
    }

    /// <summary>Shows a small circle with an i in it, which the player presses to learn more.</summary>
    /// <param name="name">Its name, which is not shown.</param>
    /// <returns>True in the step in which the player presses it.</returns>
    public bool InfoButton(string name)
    {
        uint id = FindId(name);
        int side = Look.ControlHeight;
        ScreenArea area = Current.Place(TakeWidth(side), side);
        Touch touch = AddControl(id, name, ControlKind.Button, area);
        bool wasClicked = WasChosen(touch);

        if (touch.IsHovered || touch.IsHeld)
        {
            painter.AddRoundBox(area, FindFill(touch, Style.Colors.Button));
        }

        painter.AddSign(Sign.Info, area.Center, touch.IsHovered ? Style.Colors.Text : Style.Colors.FaintText);
        PaintFocus(touch);
        return wasClicked;
    }

    /// <summary>Shows a text.</summary>
    /// <param name="text">The words. A long text goes on in the next line.</param>
    public void Text(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        AddWrappedText(text, Style.Colors.Text, Lettering.Normal);
    }

    /// <summary>Shows a text that matters less, in a pale color.</summary>
    /// <param name="text">The words. A long text goes on in the next line.</param>
    public void Note(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        AddWrappedText(text, Style.Colors.FaintText, Lettering.Normal);
    }

    /// <summary>Shows a thin line between two groups of controls.</summary>
    public void Separator()
    {
        int height = Math.Max(1, Look.Shapes.Sizes.LineWidth);
        ScreenArea area = Current.Place(Current.GetRoom(), height);
        painter.AddBox(area, Style.Colors.Line);
    }

    /// <summary>Shows a button.</summary>
    /// <param name="name">Its name, which is also the text on it.</param>
    /// <returns>True in the step in which the player clicks it, or chooses it with Enter or the space bar.</returns>
    public bool Button(string name)
    {
        return AddButton(name, isOn: false, ControlKind.Button);
    }

    /// <summary>Shows a button that stays on until it is pressed again.</summary>
    /// <param name="name">Its name, which is also the text on it.</param>
    /// <param name="isOn">Whether it is on.</param>
    /// <returns>True when the player changed it in this step.</returns>
    public bool ToggleButton(string name, ref bool isOn)
    {
        bool wasClicked = AddButton(name, isOn, ControlKind.ToggleButton);
        isOn ^= wasClicked;
        return wasClicked;
    }

    /// <summary>Shows a box with a check mark, and its name beside it.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="isOn">Whether it has the check mark.</param>
    /// <returns>True when the player changed it in this step.</returns>
    public bool CheckBox(string name, ref bool isOn)
    {
        uint id = FindId(name);
        string shown = FindShownName(name);
        int size = Look.TextHeight;
        float textWidth = shown.Length == 0 ? 0f : Look.Spacing + Look.MeasureWidth(shown);
        ScreenArea area = Current.Place(TakeWidth(size + textWidth), Look.ControlHeight);
        Touch touch = AddControl(id, name, ControlKind.CheckBox, area);
        bool wasClicked = WasChosen(touch);
        isOn ^= wasClicked;

        ScreenArea box = new(area.Left, MathF.Floor(area.Center.Y - (size / 2f)), size, size);
        painter.AddRoundBox(box, isOn ? Style.Colors.On : FindFill(touch, Style.Colors.Field));
        painter.AddOutline(box, touch.IsHovered ? Style.Colors.Text : Style.Colors.Line);

        if (isOn)
        {
            painter.AddSign(Sign.Check, box.Center, Style.Colors.OnText);
        }

        AddTextInside(shown, area with { Left = box.Right + Look.Spacing, Width = area.Width - size }, Style.Colors.Text);
        PaintFocus(touch);
        return wasClicked;
    }

    /// <summary>Shows tabs side by side, of which one is open. They go on in a second row when there is no more room.</summary>
    /// <param name="name">The name of all of them together, which is not shown.</param>
    /// <param name="tabs">What is on the tabs.</param>
    /// <param name="open">The index of the open one.</param>
    /// <returns>True when the player opened another one in this step.</returns>
    public bool Tabs(string name, IReadOnlyList<string> tabs, ref int open)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentOutOfRangeException.ThrowIfZero(tabs.Count, nameof(tabs));
        uint id = FindId(name);
        float width = TakeWidth();
        ScreenArea area = Current.Place(width, FindTabsHeight(tabs, width));
        Touch touch = AddControl(id, name, ControlKind.Tabs, area);
        int before = open;

        if (touch.HasFocus)
        {
            open = Math.Clamp(open + (int)TakeSteps(EditingKey.Left, EditingKey.Right), 0, tabs.Count - 1);
        }

        Vector2 place = new(area.Left, area.Top);
        float right = area.Left;

        for (int index = 0; index < tabs.Count; index++)
        {
            ScreenArea tab = FindTab(tabs[index], area, ref place);
            right = Math.Max(right, tab.Right);
            bool isHovered = touch.IsHovered && tab.Contains(mouse);

            if (touch.WasPressed && isHovered)
            {
                open = index;
            }

            PaintTab(tabs[index], tab, index == open, isHovered);
        }

        // The room beside the tabs belongs to them, but a frame around it would look as if something were there.
        PaintFocus(touch with { Area = area with { Width = right - area.Left } });
        return open != before;
    }

    /// <summary>
    /// Takes a place for a control that the program draws itself, such as a card with a picture. The mouse and the keyboard work as with a
    /// button. Draw it with <see cref="PaintBox"/>, <see cref="PaintText"/> and <see cref="PaintSprite"/>.
    /// </summary>
    /// <param name="name">Its name, which is not shown.</param>
    /// <param name="width">Its width in units, or 0 for all the room in the line.</param>
    /// <param name="height">Its height in units, or 0 for all the room in the area.</param>
    /// <returns>Where it is, and what the player does with it.</returns>
    public OwnControl AddOwnControl(string name, float width, float height)
    {
        NumberCheck.ThrowIfBelowZero(width, nameof(width));
        NumberCheck.ThrowIfBelowZero(height, nameof(height));
        uint id = FindId(name);
        ScreenArea area = Current.Place(
            width == 0f ? Current.GetRoom() : Look.ToPixels(width), height == 0f ? Current.Free.Height : Look.ToPixels(height));
        return RunOwnControl(id, name, area);
    }

    private OwnControl RunOwnControl(uint id, string name, ScreenArea area)
    {
        Touch touch = AddControl(id, name, ControlKind.Own, area);
        bool wasClicked = WasChosen(touch);
        PaintFocus(touch);
        return new OwnControl(area, touch.IsHovered, touch.IsHeld, touch.HasFocus, wasClicked, touch.WasDoubleClicked);
    }

    /// <summary>
    /// The same as <see cref="AddOwnControl"/>, with its name beside it as for a field. The control itself takes the rest of the line.
    /// </summary>
    /// <param name="name">Its name, which is shown.</param>
    /// <param name="height">Its height in units.</param>
    /// <returns>Where it is, without its name, and what the player does with it.</returns>
    public OwnControl AddNamedOwnControl(string name, float height)
    {
        NumberCheck.ThrowIfNotAboveZero(height, nameof(height));
        uint id = FindId(name);
        ScreenArea area = PlaceWithName(name, Look.ToPixels(height));
        return RunOwnControl(id, name, area);
    }

    /// <summary>Draws a box as a part of the controls. What is outside the current area is cut off.</summary>
    /// <param name="area">Where it is, in pixels.</param>
    /// <param name="color">The color.</param>
    /// <param name="hasRoundCorners">Whether it has the corners of the other controls.</param>
    public void PaintBox(ScreenArea area, Color color, bool hasRoundCorners = false)
    {
        if (hasRoundCorners)
        {
            painter.AddRoundBox(area, color);
        }
        else
        {
            painter.AddBox(area, color);
        }
    }

    /// <summary>Draws a text as a part of the controls, in the font of the program. What is outside the current area is cut off.</summary>
    /// <param name="text">The words. The program should keep the string, because making a new one in every step makes garbage.</param>
    /// <param name="place">The top left corner of the first line, in pixels.</param>
    /// <param name="color">The color, or null for that of all texts.</param>
    /// <param name="wrapWidth">How wide a line can be in pixels, or null for one line.</param>
    public void PaintText(string text, Vector2 place, Color? color = null, float? wrapWidth = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        painter.AddText(text, place, color ?? Style.Colors.Text, wrapWidth: wrapWidth);
    }

    /// <summary>Draws a picture as a part of the controls. What is outside the current area is cut off.</summary>
    /// <param name="sprite">The picture, with its place and size in pixels. It cannot be turned or mirrored.</param>
    public void PaintSprite(in Sprite sprite)
    {
        painter.AddSprite(sprite);
    }

    /// <summary>Finds out how much room a text needs.</summary>
    /// <param name="text">The words.</param>
    /// <param name="wrapWidth">How wide a line can be in pixels, or null for one line.</param>
    /// <returns>The size in pixels.</returns>
    public Vector2 MeasureText(string text, float? wrapWidth = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Look.MeasureWrapped(text, wrapWidth ?? float.MaxValue);
    }

    private bool AddButton(string name, bool isOn, ControlKind kind)
    {
        uint id = FindId(name);
        string shown = FindShownName(name);
        ScreenArea area = Current.Place(TakeWidth(Math.Min(FindButtonWidth(shown), Current.GetRoom())), Look.ControlHeight);
        Touch touch = AddControl(id, name, kind, area);
        bool wasClicked = WasChosen(touch);
        bool isLit = isOn ^ (wasClicked && kind == ControlKind.ToggleButton);
        PanelColors colors = Style.Colors;

        Color fill = isLit ? colors.On : FindFill(touch, colors.Button);
        painter.AddRoundBox(area, fill);
        painter.AddOutline(area, touch.IsHovered ? colors.Text : colors.Line);
        AddTextInside(
            shown, area, isLit ? colors.OnText : colors.Text, isLit ? Lettering.Bold : Lettering.Normal, TextAlignment.Center);
        PaintFocus(touch);
        return wasClicked;
    }

    /// <summary>The bold letters are wider, so a button does not change its size when it goes on.</summary>
    private float FindButtonWidth(string shownName)
    {
        float text = Math.Max(Look.MeasureWidth(shownName), Look.MeasureWidth(shownName, Lettering.Bold));
        return MathF.Ceiling(text) + (2 * Look.Padding);
    }

    /// <summary>Says whether the player clicked a control, or chose it with the keyboard. A key that is held counts once.</summary>
    private bool WasChosen(in Touch touch)
    {
        return touch.WasClicked || WasChosenWithKeys(touch);
    }

    private bool WasChosenWithKeys(in Touch touch)
    {
        return touch.HasFocus && (keys.TakePress(EditingKey.Enter) | keys.TakePress(EditingKey.Space));
    }

    /// <summary>Takes two opposite keys, and says how far they go together. Shift goes ten times as far.</summary>
    private float TakeSteps(EditingKey back, EditingKey forward)
    {
        float steps = 0f;

        while (keys.Take(back, out Keystroke taken))
        {
            steps -= taken.HasShift ? 10f : 1f;
        }

        while (keys.Take(forward, out Keystroke taken))
        {
            steps += taken.HasShift ? 10f : 1f;
        }

        return steps;
    }

    private void AddWrappedText(string text, Color color, Lettering lettering)
    {
        float room = Current.GetRoom();
        Vector2 size = Look.MeasureWrapped(text, room, lettering);
        ScreenArea area = Current.Place(MathF.Ceiling(size.X), size.Y, Look.ControlHeight);
        painter.AddText(text, new Vector2(area.Left, area.Top), color, lettering, wrapWidth: Math.Max(1f, room));
    }

    /// <summary>Writes one line into the middle of the height of an area, and cuts off what does not fit.</summary>
    private void AddTextInside(
        string text, ScreenArea area, Color color, Lettering lettering = Lettering.Normal, TextAlignment alignment = TextAlignment.Left)
    {
        ScreenArea clip = painter.Clip;
        painter.Clip = clip.Intersect(area);
        float left = alignment switch
        {
            TextAlignment.Center => area.Center.X,
            TextAlignment.Right => area.Right,
            _ => area.Left,
        };
        painter.AddText(
            text, new Vector2(left, MathF.Floor(area.Center.Y - (Look.TextHeight / 2f))), color, lettering, alignment);
        painter.Clip = clip;
    }

    private float FindTabsHeight(IReadOnlyList<string> tabs, float width)
    {
        ScreenArea area = new(0f, 0f, width, 0f);
        Vector2 place = Vector2.Zero;

        for (int index = 0; index < tabs.Count; index++)
        {
            FindTab(tabs[index], area, ref place);
        }

        return place.Y + Look.ControlHeight;
    }

    /// <summary>Finds the place of the next tab, in a new row when it does not fit in this one.</summary>
    private ScreenArea FindTab(string text, ScreenArea area, ref Vector2 place)
    {
        float width = Math.Min(FindButtonWidth(text), area.Width);

        if (place.X > area.Left && place.X + width > area.Right)
        {
            place = new Vector2(area.Left, place.Y + Look.ControlHeight);
        }

        ScreenArea tab = new(place.X, place.Y, width, Look.ControlHeight);
        place.X += width;
        return tab;
    }

    private void PaintTab(string text, ScreenArea tab, bool isOpen, bool isHovered)
    {
        PanelColors colors = Style.Colors;
        painter.AddBox(tab, isOpen ? colors.Pressed : isHovered ? colors.Hovered : colors.Button);
        int line = Look.Shapes.Sizes.LineWidth;
        painter.AddBox(tab with { Top = tab.Bottom - line, Height = line }, colors.Line);

        if (isOpen)
        {
            painter.AddBox(tab with { Height = Look.Shapes.Sizes.FocusWidth }, colors.On);
        }

        AddTextInside(text, tab, isOpen ? colors.Text : colors.FaintText, isOpen ? Lettering.Bold : Lettering.Normal, TextAlignment.Center);
    }
}
