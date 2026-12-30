// 261228_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Fields for text of several lines.</content>
public sealed partial class ToolScreen
{
    /// <summary>How many lines one notch of the mouse wheel scrolls in a text.</summary>
    private const float WheelLines = 3f;

    /// <summary>Shows a field for text of several lines, with its name above it or beside it.</summary>
    /// <remarks>
    /// Long lines break between words, and the text scrolls with the cursor and the mouse wheel. Enter begins a new line, Tab goes on to
    /// the next control, and Escape brings back the text from before. The value changes with every letter, and its lines end with
    /// <c>\n</c>.
    /// </remarks>
    /// <param name="name">Its name. One that begins with <c>##</c> is not shown.</param>
    /// <param name="text">The text.</param>
    /// <param name="example">What an empty field shows in a pale color.</param>
    /// <param name="lines">How many lines can be seen at once.</param>
    /// <param name="mostCharacters">The most characters that fit.</param>
    /// <param name="mostLines">
    /// Up to how many lines the field grows with its text, after which it scrolls. 0 keeps it at <paramref name="lines"/>.
    /// </param>
    /// <param name="isNameBeside">Whether the name is beside the field, as for a field of one line.</param>
    /// <returns>True when the player changed the text in this step.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="lines"/> or <paramref name="mostCharacters"/> is below 1, or when <paramref name="mostLines"/> is
    /// not 0 and below <paramref name="lines"/>.
    /// </exception>
    public bool TextArea(
        string name,
        ref string text,
        string example = "",
        int lines = 6,
        int mostCharacters = 4000,
        int mostLines = 0,
        bool isNameBeside = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(example);
        ArgumentOutOfRangeException.ThrowIfLessThan(lines, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostCharacters, 1);

        if (mostLines != 0)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(mostLines, lines);
        }

        uint id = FindId(name);
        FieldState state = FindField(id);
        state.Lines ??= new TextLines();

        // The lines of the step before say how high it is now.
        int shownLines = mostLines == 0 ? lines : Math.Clamp(state.Lines.Count, lines, mostLines);
        float height = (shownLines * Look.TextHeight) + Look.Padding;
        ScreenArea area = isNameBeside ? PlaceWithName(name, height) : PlaceTextArea(name, height);
        Touch touch = AddControl(id, name, ControlKind.Field, area);
        ScreenArea inner = area.Shrink(Look.Padding / 2f);
        bool wasChanged = false;
        bool hasMovedCursor = false;

        if (touch.HasFocus)
        {
            state.Editor.HasLines = true;
            state.Editor.MostCharacters = mostCharacters;
            StartEditingArea(state, text);
            state.Lines.Fit(text, inner.Width, Look);
            int cursorBefore = state.Editor.Cursor;
            string textBefore = text;
            PointInArea(state, touch, inner);
            wasChanged = TypeIntoArea(state, ref text, inner);
            IsChanging |= state.HasEdited;
            hasMovedCursor = state.Editor.Cursor != cursorBefore || !ReferenceEquals(textBefore, text);
        }
        else if (state.HasKeyboard)
        {
            state.HasKeyboard = false;
            state.HasEdited = false;
        }

        state.Lines.Fit(text, inner.Width, Look);
        ScrollArea(state, inner, hasMovedCursor);
        PaintTextArea(touch, state, text, inner, example);
        return wasChanged;
    }

    private ScreenArea PlaceTextArea(string name, float height)
    {
        string shown = FindShownName(name);
        float width = TakeWidth();
        nextRoomRight = 0f;
        int nameHeight = shown.Length == 0 ? 0 : Look.TextHeight;
        ScreenArea both = Current.Place(width, nameHeight + height);

        if (nameHeight > 0)
        {
            AddTextInside(shown, both with { Height = nameHeight }, Style.Colors.Text);
        }

        return both with { Top = both.Top + nameHeight, Height = height };
    }

    private void StartEditingArea(FieldState state, string text)
    {
        // Unlike in a field of one line, nothing is marked, so that a key does not replace a long text.
        if (!state.HasKeyboard)
        {
            state.HasKeyboard = true;
            state.HasEdited = false;
            state.TextBefore = text;
            state.Editor.Start(text);
            state.LastActionStep = time.StepNumber;
        }
        else if (state.Editor.Text != text)
        {
            // The program changed it meanwhile.
            state.Editor.Start(text);
            state.HasEdited = false;
            state.TextBefore = text;
        }
    }

    private void PointInArea(FieldState state, in Touch touch, ScreenArea inner)
    {
        if (!touch.IsHeld)
        {
            state.IsMarkingWord = false;
            return;
        }

        TextLines lines = state.Lines!;
        int line = (int)MathF.Floor((mouse.Y - inner.Top + state.Scroll) / Look.TextHeight);
        int place = FindPlaceInLine(lines, Math.Clamp(line, 0, lines.Count - 1), mouse.X - inner.Left);

        if (touch.WasDoubleClicked)
        {
            state.Editor.MarkWord(place);
            state.IsMarkingWord = true;
        }
        else if (touch.WasPressed)
        {
            state.Editor.MoveTo(place, isMarking: false);
        }
        else if (!state.IsMarkingWord && place != state.Editor.Cursor)
        {
            state.Editor.MoveTo(place, isMarking: true);
        }

        state.LastActionStep = time.StepNumber;
    }

    private bool TypeIntoArea(FieldState state, ref string text, ScreenArea inner)
    {
        bool wasChanged = false;

        for (int index = 0; index < keys.Now.Count;)
        {
            Keystroke keystroke = keys.Now[index];
            bool wasTaken = true;

            if (keystroke.Is(EditingKey.Enter))
            {
                state.Editor.InsertLineBreak();
            }
            else if (keystroke.Is(EditingKey.Escape) && state.HasEdited)
            {
                state.Editor.Start(state.TextBefore);
                state.EndChange();
            }
            else if (!MoveBetweenLines(state, keystroke, inner))
            {
                wasTaken = state.Editor.Take(keystroke, out string? copied);
                CopiedText = copied ?? CopiedText;
            }

            if (state.Editor.Text != text)
            {
                text = state.Editor.Text;
                state.HasEdited = !keystroke.Is(EditingKey.Escape);
                state.Lines!.Fit(text, inner.Width, Look);
                wasChanged = true;
            }

            if (wasTaken)
            {
                state.LastActionStep = time.StepNumber;
                keys.RemoveAt(index);
            }
            else
            {
                index++;
            }
        }

        return wasChanged;
    }

    /// <summary>Up, Down, Page Up, Page Down, Home and End go by the lines that are shown. With Control, Home and End go by the text.</summary>
    private bool MoveBetweenLines(FieldState state, in Keystroke keystroke, ScreenArea inner)
    {
        if (keystroke.Kind != KeystrokeKind.Key)
        {
            return false;
        }

        TextLines lines = state.Lines!;
        int line = lines.FindLine(state.Editor.Cursor);
        int page = Math.Max(1, (int)(inner.Height / Look.TextHeight));
        int? rows = keystroke.Key switch
        {
            EditingKey.Up => -1,
            EditingKey.Down => 1,
            EditingKey.PageUp => -page,
            EditingKey.PageDown => page,
            _ => null,
        };

        if (rows is int down)
        {
            int target = line + down;
            float across = Look.MeasureWidth(state.Editor.Text.AsSpan(
                lines.GetStart(line), state.Editor.Cursor - lines.GetStart(line)));
            int place = target < 0 ? 0 : target >= lines.Count ? state.Editor.Text.Length : FindPlaceInLine(lines, target, across);
            state.Editor.MoveTo(place, keystroke.HasShift);
            return true;
        }

        if (!keystroke.HasControl && keystroke.Key is EditingKey.Home or EditingKey.End)
        {
            int place = keystroke.Key == EditingKey.Home ? lines.GetStart(line) : lines.GetEnd(line);
            state.Editor.MoveTo(place, keystroke.HasShift);
            return true;
        }

        return false;
    }

    private int FindPlaceInLine(TextLines lines, int line, float distance)
    {
        int start = lines.GetStart(line);
        return Math.Min(start + FindPlace(lines[line], distance), lines.GetEnd(line));
    }

    private void ScrollArea(FieldState state, ScreenArea inner, bool hasMovedCursor)
    {
        float lineHeight = Look.TextHeight;
        float most = Math.Max(0f, (state.Lines!.Count * lineHeight) - inner.Height);

        if (most > 0f && wheelTurn != 0f && layer == topLayer && inner.Intersect(painter.Clip).Contains(mouse))
        {
            state.Scroll -= wheelTurn * WheelLines * lineHeight;
            wheelTurn = 0f;
        }

        if (hasMovedCursor)
        {
            float top = state.Lines.FindLine(state.Editor.Cursor) * lineHeight;
            state.Scroll = Math.Clamp(state.Scroll, top + lineHeight - inner.Height, Math.Max(top, top + lineHeight - inner.Height));
        }

        state.Scroll = MathF.Round(Math.Clamp(state.Scroll, 0f, most));
    }

    private void PaintTextArea(in Touch touch, FieldState state, string text, ScreenArea inner, string example)
    {
        PanelColors colors = Style.Colors;
        painter.AddRoundBox(touch.Area, touch.IsHovered && !touch.HasFocus ? colors.Hovered : colors.Field);
        painter.AddOutline(touch.Area, touch.IsHovered ? colors.Text : colors.Line);
        ScreenArea clip = painter.Clip;
        painter.Clip = clip.Intersect(inner with { Width = inner.Width + 1f });

        if (text.Length == 0)
        {
            painter.AddText(example, new Vector2(inner.Left, inner.Top), colors.FaintText, wrapWidth: inner.Width);
        }
        else
        {
            PaintLines(touch, state, inner);
        }

        long halfBlinks = (long)((time.StepNumber - state.LastActionStep) / (BlinkSeconds * StepsPerSecond));

        if (touch.HasFocus && halfBlinks % 2 == 0)
        {
            TextLines lines = state.Lines!;
            int line = lines.FindLine(state.Editor.Cursor);
            float left = inner.Left
                + Look.MeasureWidth(text.AsSpan(lines.GetStart(line), state.Editor.Cursor - lines.GetStart(line)));
            float top = inner.Top + (line * Look.TextHeight) - state.Scroll;
            painter.AddBox(new ScreenArea(left, top, Math.Max(1, Look.ToPixels(1.5f)), Look.TextHeight), colors.Text);
        }

        painter.Clip = clip;
        PaintPlaceInText(touch.Area, inner.Height, state);
        PaintFocus(touch);
    }

    private void PaintLines(in Touch touch, FieldState state, ScreenArea inner)
    {
        PanelColors colors = Style.Colors;
        TextLines lines = state.Lines!;
        int first = (int)(state.Scroll / Look.TextHeight);

        for (int line = first; line < lines.Count; line++)
        {
            float top = inner.Top + (line * Look.TextHeight) - state.Scroll;

            if (top >= inner.Bottom)
            {
                return;
            }

            if (touch.HasFocus && state.Editor.HasMarked)
            {
                PaintMarked(state.Editor, lines, line, new Vector2(inner.Left, top));
            }

            painter.AddText(lines[line], new Vector2(inner.Left, top), colors.Text);
        }
    }

    private void PaintMarked(TextEditor editor, TextLines lines, int line, Vector2 corner)
    {
        int start = lines.GetStart(line);
        int from = Math.Clamp(editor.MarkedStart - start, 0, lines[line].Length);
        int to = Math.Clamp(editor.MarkedStart + editor.MarkedLength - start, 0, lines[line].Length);

        if (to > from)
        {
            float left = corner.X + Look.MeasureWidth(lines[line].AsSpan(0, from));
            float width = Look.MeasureWidth(lines[line].AsSpan(from, to - from));
            painter.AddBox(new ScreenArea(left, corner.Y, width, Look.TextHeight), Style.Colors.Marked);
        }
    }

    /// <summary>A thin bar on the right that shows which part of a long text can be seen.</summary>
    private void PaintPlaceInText(ScreenArea area, float viewHeight, FieldState state)
    {
        float content = state.Lines!.Count * Look.TextHeight;

        if (content <= viewHeight)
        {
            return;
        }

        float thick = Math.Max(2, Look.ToPixels(3f));
        float room = area.Height - (2f * thick);
        float height = MathF.Round(Math.Max(thick * 2f, room * viewHeight / content));
        float top = area.Top + thick + MathF.Round((room - height) * state.Scroll / (content - viewHeight));
        painter.AddBox(new ScreenArea(area.Right - (2f * thick), top, thick, height), Style.Colors.Line);
    }
}
