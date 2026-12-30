// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Lists that scroll, and choosing from a list that opens.</content>
public sealed partial class ToolScreen
{
    /// <summary>How many lines a list that opens shows at once.</summary>
    private const int MostOpenLines = 10;

    private readonly Dictionary<uint, ListState> lists = [];

    /// <summary>Gets whether the player double clicked a line of the last list in this step, or pressed Enter on it.</summary>
    public bool WasListEntered { get; private set; }

    /// <summary>Shows a list from which the player chooses one line. It scrolls with the wheel, its bar and the keyboard.</summary>
    /// <remarks>Only the lines that can be seen cost time, so a list can have thousands.</remarks>
    /// <param name="name">Its name, which is not shown.</param>
    /// <param name="lines">What is in the list.</param>
    /// <param name="chosen">The index of the chosen line, or -1 for none.</param>
    /// <param name="height">Its height in units, or 0 for all the room that is left in the area.</param>
    /// <returns>True when the player chose another line in this step.</returns>
    public bool List(string name, IReadOnlyList<string> lines, ref int chosen, float height)
    {
        ArgumentNullException.ThrowIfNull(lines);
        NumberCheck.ThrowIfBelowZero(height, nameof(height));
        uint id = FindId(name);
        ScreenArea area = Current.Place(TakeWidth(), height == 0f ? Current.Free.Height : Look.ToPixels(height));
        painter.AddRoundBox(area, Style.Colors.Field);
        int before = chosen;
        WasListEntered = RunList(id, name, area, lines, ref chosen, isChosenWithOneClick: false);
        painter.AddOutline(area, last.IsHovered ? Style.Colors.Text : Style.Colors.Line);
        PaintFocus(last);
        return chosen != before;
    }

    /// <summary>Shows what is chosen, with its name on the left, and a list of everything else when the player opens it.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="options">What can be chosen.</param>
    /// <param name="chosen">The index of the chosen one, or -1 for none.</param>
    /// <returns>True when the player chose another one in this step.</returns>
    public bool Choice(string name, IReadOnlyList<string> options, ref int chosen)
    {
        ArgumentNullException.ThrowIfNull(options);
        uint id = FindId(name);
        ScreenArea area = PlaceWithName(name);
        Touch touch = AddControl(id, name, ControlKind.Choice, area);
        PaintChoice(touch, chosen >= 0 && chosen < options.Count ? options[chosen] : "");
        ListState state = FindList(id);

        if (WasChosen(touch) && options.Count > 0)
        {
            Open(id, isQuestion: false);
            state.Highlighted = chosen;
            state.LastChosen = -1;
        }

        if (!IsOpen(id))
        {
            return false;
        }

        int highlighted = state.Highlighted;
        bool wasPicked = ShowOptions(id, area, options, ref highlighted);
        state.Highlighted = highlighted;
        last = touch;

        if (!wasPicked)
        {
            return false;
        }

        Close(id);
        bool isOther = highlighted != chosen;
        chosen = highlighted;
        return isOther;
    }

    private bool ShowOptions(uint id, ScreenArea control, IReadOnlyList<string> options, ref int highlighted)
    {
        int lineHeight = FindLineHeight();
        int inset = Look.Shapes.Sizes.LineWidth + 1;
        float wanted = (Math.Min(options.Count, MostOpenLines) * lineHeight) + (2 * inset);
        float below = screenArea.Bottom - control.Bottom;
        float above = control.Top;
        bool opensUpward = wanted > below && above > below;
        float height = Math.Min(wanted, Math.Max(lineHeight + (2 * inset), opensUpward ? above : below));
        ScreenArea area = control with { Top = opensUpward ? control.Top - height : control.Bottom, Height = height };

        BeginPopup(id, area, "options");
        bool wasPicked = RunList(
            ControlName.Combine(id, 1), "options", area.Shrink(inset), options, ref highlighted, isChosenWithOneClick: true);
        EndPopup();
        return wasPicked && highlighted >= 0;
    }

    /// <summary>Runs a list in a place that is ready.</summary>
    /// <returns>True when the player wants the chosen line, and does not only look at it.</returns>
    private bool RunList(
        uint id, string name, ScreenArea area, IReadOnlyList<string> lines, ref int chosen, bool isChosenWithOneClick)
    {
        ListState state = FindList(id);
        int lineHeight = FindLineHeight();
        float contentHeight = lines.Count * lineHeight;
        state.Scroller.Fit(contentHeight, area.Height);
        ScreenArea view = state.Scroller.IsShown ? area with { Width = Math.Max(0f, area.Width - Look.ScrollBarWidth) } : area;

        // The bar is a control of its own beside the lines.
        ScreenArea clip = painter.Clip;
        painter.Clip = clip.Intersect(area);
        RunScroller(state.Scroller, ControlName.Combine(id, 2), area, contentHeight);
        painter.Clip = clip.Intersect(view);
        Touch touch = AddControl(id, name, ControlKind.List, view);
        int pointed = touch.IsHovered || touch.IsHeld ? (int)MathF.Floor((mouse.Y - area.Top + state.Scroller.Position) / lineHeight) : -1;
        pointed = pointed < lines.Count ? pointed : -1;

        if ((touch.WasPressed || (touch.IsHeld && isChosenWithOneClick)) && pointed >= 0)
        {
            chosen = state.LastChosen = pointed;
        }

        bool wasEntered = pointed >= 0 && (touch.WasDoubleClicked || (isChosenWithOneClick && touch.WasClicked));

        if (touch.HasFocus && lines.Count > 0)
        {
            chosen = MoveInList(chosen, lines.Count, Math.Max(1, (int)(area.Height / lineHeight)));
            wasEntered |= WasChosenWithKeys(touch) && chosen >= 0;
        }

        if (chosen != state.LastChosen)
        {
            state.LastChosen = chosen;
            state.Scroller.Reveal(chosen * lineHeight, (chosen + 1) * lineHeight, area.Height);
        }

        PaintLines(view, lines, chosen, pointed, state.Scroller.Position, lineHeight);
        painter.Clip = clip;

        // The line around it belongs around everything, also around the bar.
        last = touch with { Area = area };
        return wasEntered;
    }

    private int MoveInList(int chosen, int count, int linesPerPage)
    {
        int wanted = chosen + (int)TakeSteps(EditingKey.Up, EditingKey.Down);

        if (keys.Take(EditingKey.PageUp, out _))
        {
            wanted -= linesPerPage;
        }

        if (keys.Take(EditingKey.PageDown, out _))
        {
            wanted += linesPerPage;
        }

        wanted = keys.Take(EditingKey.Home, out _) ? 0 : wanted;
        wanted = keys.Take(EditingKey.End, out _) ? count - 1 : wanted;
        return wanted == chosen ? chosen : Math.Clamp(wanted, 0, count - 1);
    }

    private int FindLineHeight()
    {
        return Look.TextHeight + Look.Spacing;
    }

    private ListState FindList(uint id)
    {
        if (!lists.TryGetValue(id, out ListState? state))
        {
            state = new ListState();
            lists.Add(id, state);
        }

        return state;
    }

    private void PaintLines(ScreenArea view, IReadOnlyList<string> lines, int chosen, int pointed, float scrolled, int lineHeight)
    {
        PanelColors colors = Style.Colors;
        int first = (int)(scrolled / lineHeight);
        int end = Math.Min(lines.Count, (int)MathF.Ceiling((scrolled + view.Height) / lineHeight));

        for (int index = first; index < end; index++)
        {
            ScreenArea line = new(view.Left, view.Top + (index * lineHeight) - scrolled, view.Width, lineHeight);

            if (index == chosen)
            {
                painter.AddBox(line, colors.On);
            }
            else if (index == pointed)
            {
                painter.AddBox(line, colors.Hovered);
            }

            ScreenArea text = line with { Left = line.Left + Look.Padding, Width = Math.Max(0f, line.Width - Look.Padding) };
            AddTextInside(lines[index], text, index == chosen ? colors.OnText : colors.Text);
        }
    }

    private void PaintChoice(in Touch touch, string text)
    {
        PanelColors colors = Style.Colors;
        ScreenArea area = touch.Area;
        painter.AddRoundBox(area, FindFill(touch, colors.Button));
        painter.AddOutline(area, touch.IsHovered ? colors.Text : colors.Line);
        float arrow = area.Height;
        AddTextInside(
            text,
            area with { Left = area.Left + Look.Padding, Width = Math.Max(0f, area.Width - Look.Padding - arrow) },
            colors.Text);
        painter.AddSign(Sign.ArrowDown, new Vector2(area.Right - (arrow / 2f), area.Center.Y), colors.Text);
        PaintFocus(touch);
    }

    /// <summary>What a list remembers from one step to the next.</summary>
    private sealed class ListState
    {
        public Scroller Scroller { get; } = new();

        /// <summary>The chosen line that was scrolled into sight already.</summary>
        public int LastChosen { get; set; } = -1;

        /// <summary>The line that a list that opens shows, before the player decides.</summary>
        public int Highlighted { get; set; }
    }
}
