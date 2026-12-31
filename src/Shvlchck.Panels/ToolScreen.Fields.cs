// 261230_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Fields for text and for searching.</content>
public sealed partial class ToolScreen
{
    /// <summary>How long the cursor can be seen, and then not, in seconds.</summary>
    private const float BlinkSeconds = 0.5f;

    /// <summary>In an area that is narrower than this, the name of a control is above it and not beside it, in units.</summary>
    private const float LeastWidthForNames = 230f;

    private readonly Dictionary<uint, FieldState> fields = [];

    /// <summary>Shows a field for one line of text, with its name on the left.</summary>
    /// <remarks>
    /// The value changes with every letter. Escape brings back the text from before, and Enter ends the change, which counts for
    /// <see cref="IsChanging"/>.
    /// </remarks>
    /// <param name="name">Its name. One that begins with <c>##</c> is not shown, and the field takes the whole line.</param>
    /// <param name="text">The text.</param>
    /// <param name="example">What an empty field shows in a pale color, such as "Name of the effect".</param>
    /// <param name="mostCharacters">The most characters that fit.</param>
    /// <returns>True when the player changed the text in this step.</returns>
    public bool TextField(string name, ref string text, string example = "", int mostCharacters = 1000)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(example);
        ArgumentOutOfRangeException.ThrowIfLessThan(mostCharacters, 1);
        uint id = FindId(name);
        ScreenArea area = PlaceWithName(name);
        return EditText(id, name, area, ref text, new FieldLook(example, mostCharacters, 0f), isChange: true);
    }

    /// <summary>Shows a field for searching, with a magnifier and a cross that empties it. It takes the whole line.</summary>
    /// <param name="name">Its name, which is not shown.</param>
    /// <param name="text">What the player searches for.</param>
    /// <param name="example">What an empty field shows in a pale color, such as "Search".</param>
    /// <returns>True when the player changed the text in this step.</returns>
    public bool SearchField(string name, ref string text, string example)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(example);
        uint id = FindId(name);
        int side = Look.ControlHeight;
        ScreenArea area = Current.Place(TakeWidth(), side);
        bool hasCross = text.Length > 0;

        // The cross lies on the field, so it has to look at the mouse first.
        ScreenArea cross = area with { Left = area.Right - side, Width = side };
        bool wasEmptied = hasCross && wasMousePressed && !wasPressTaken && layer == topLayer && disabledDepth == 0
            && cross.Intersect(painter.Clip).Contains(mouse);

        if (wasEmptied)
        {
            text = "";
        }

        FieldLook fieldLook = new(example, 1000, side - Look.Padding) { RightSpace = side - Look.Padding };
        bool wasChanged = EditText(id, name, area, ref text, fieldLook, isChange: true) || wasEmptied;
        painter.AddSign(Sign.Magnifier, new Vector2(area.Left + (side / 2f), area.Center.Y), Style.Colors.FaintText);

        if (text.Length > 0)
        {
            bool isHovered = last.IsHovered && cross.Contains(mouse);
            painter.AddSign(Sign.Cross, cross.Center, isHovered ? Style.Colors.Text : Style.Colors.FaintText);
        }

        return wasChanged;
    }

    /// <summary>Writes the name of a control, and gives the place for the control itself.</summary>
    private ScreenArea PlaceWithName(string name)
    {
        return PlaceWithName(name, Look.ControlHeight);
    }

    /// <summary>The same for a control that is higher than one line. The name stands beside its first line.</summary>
    private ScreenArea PlaceWithName(string name, float height)
    {
        string shown = FindShownName(name);
        float width = TakeWidth();
        float roomRight = nextRoomRight;
        nextRoomRight = 0f;
        float? givenNameWidth = nextNameWidth;
        nextNameWidth = null;
        float lineWidth = Math.Max(0f, width - roomRight);

        if (shown.Length == 0)
        {
            return Current.Place(lineWidth, height);
        }

        if (width < LeastWidthForNames * Look.Scale)
        {
            int nameHeight = Look.TextHeight;
            ScreenArea both = Current.Place(lineWidth, nameHeight + height);
            AddTextInside(shown, both with { Height = nameHeight }, Style.Colors.Text);
            return both with { Top = both.Top + nameHeight, Height = height };
        }

        ScreenArea line = Current.Place(lineWidth, height);
        float nameWidth = givenNameWidth ?? MathF.Round(width * Look.NamePart);
        ScreenArea nameArea = line with { Width = Math.Max(0f, nameWidth - Look.Spacing), Height = Math.Min(height, Look.ControlHeight) };
        AddTextInside(
            shown, nameArea, Style.Colors.Text, alignment: AlignsNamesRight ? TextAlignment.Right : TextAlignment.Left);
        return line with { Left = line.Left + nameWidth, Width = Math.Max(0f, lineWidth - nameWidth) };
    }

    /// <summary>Says whether the field with the keyboard uses a shortcut itself.</summary>
    private bool DoesFieldNeed(char letter)
    {
        if (!isFocusAField || !fields.TryGetValue(focusId, out FieldState? state))
        {
            return false;
        }

        return letter switch
        {
            'a' or 'c' or 'x' or 'v' => true,
            'z' => state.Editor.CanUndo || state.Editor.CanRedo,
            'y' => state.Editor.CanRedo,
            _ => false,
        };
    }

    private FieldState FindField(uint id)
    {
        if (!fields.TryGetValue(id, out FieldState? state))
        {
            state = new FieldState();
            fields.Add(id, state);
        }

        return state;
    }

    /// <summary>Shows a field and lets the player type in it.</summary>
    /// <param name="id">The number of the control.</param>
    /// <param name="name">Its name.</param>
    /// <param name="area">Where it is.</param>
    /// <param name="text">The text.</param>
    /// <param name="fieldLook">How it looks.</param>
    /// <param name="isChange">False when the text is only a draft, such as a number that counts after Enter.</param>
    /// <returns>True when the text changed.</returns>
    private bool EditText(uint id, string name, ScreenArea area, ref string text, in FieldLook fieldLook, bool isChange)
    {
        Touch touch = AddControl(id, name, ControlKind.Field, area);
        FieldState state = FindField(id);
        ScreenArea inner = ScreenArea.FromSides(
            area.Left + Look.Padding + fieldLook.LeftSpace, area.Top, area.Right - Look.Padding - fieldLook.RightSpace, area.Bottom);
        state.WasEntered = false;
        bool wasChanged = false;

        if (touch.HasFocus)
        {
            state.Editor.MostCharacters = fieldLook.MostCharacters;
            StartEditing(state, touch, text);
            PointWithMouse(state, touch, inner);
            wasChanged = TypeIntoField(state, ref text);
            IsChanging |= isChange && state.HasEdited;
            ScrollToCursor(state, inner.Width);
        }
        else if (state.HasKeyboard)
        {
            state.HasKeyboard = false;
            state.HasEdited = false;
            state.Scroll = 0f;
        }

        PaintField(touch, state, text, inner, fieldLook.Example);
        return wasChanged;
    }

    private void StartEditing(FieldState state, in Touch touch, string text)
    {
        if (!state.HasKeyboard)
        {
            state.HasKeyboard = true;
            state.HasEdited = false;
            state.TextBefore = text;
            state.Editor.Start(text);
            state.LastActionStep = time.StepNumber;

            // With the keyboard, typing replaces everything. With the mouse, the player has chosen a place.
            if (!touch.WasPressed)
            {
                state.Editor.MarkAll();
            }
        }
        else if (state.Editor.Text != text)
        {
            // The program changed it meanwhile.
            state.Editor.Start(text);
            state.HasEdited = false;
            state.TextBefore = text;
        }
    }

    private void PointWithMouse(FieldState state, in Touch touch, ScreenArea inner)
    {
        if (!touch.IsHeld)
        {
            state.IsMarkingWord = false;
            return;
        }

        int place = FindPlace(state.Editor.Text, mouse.X - inner.Left + state.Scroll);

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

    private bool TypeIntoField(FieldState state, ref string text)
    {
        bool wasChanged = false;

        for (int index = 0; index < keys.Now.Count;)
        {
            Keystroke keystroke = keys.Now[index];
            bool wasTaken;

            if (keystroke.Is(EditingKey.Enter))
            {
                state.WasEntered = true;
                state.EndChange();
                wasTaken = true;
            }
            else if (keystroke.Is(EditingKey.Escape) && state.HasEdited)
            {
                state.Editor.Start(state.TextBefore);
                state.EndChange();
                wasTaken = true;
            }
            else
            {
                wasTaken = state.Editor.Take(keystroke, out string? copied);
                CopiedText = copied ?? CopiedText;
            }

            if (state.Editor.Text != text)
            {
                text = state.Editor.Text;
                state.HasEdited = !keystroke.Is(EditingKey.Escape);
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

    private void ScrollToCursor(FieldState state, float width)
    {
        string text = state.Editor.Text;
        float cursor = Look.MeasureWidth(text.AsSpan(0, state.Editor.Cursor));
        float room = Math.Max(1f, width - Look.Shapes.Sizes.LineWidth - 1f);
        float most = Math.Max(0f, Look.MeasureWidth(text) - room);
        state.Scroll = MathF.Round(Math.Clamp(Math.Clamp(state.Scroll, cursor - room, cursor), 0f, most));
    }

    /// <summary>Finds the place between two characters that is nearest to a distance from the start of the text.</summary>
    private int FindPlace(string text, float distance)
    {
        int place = 0;
        float left = 0f;

        while (place < text.Length)
        {
            int next = TextEditor.FindNext(text, place);
            float width = Look.MeasureWidth(text.AsSpan(place, next - place));

            if (distance < left + (width / 2f))
            {
                break;
            }

            left += width;
            place = next;
        }

        return place;
    }

    private void PaintField(in Touch touch, FieldState state, string text, ScreenArea inner, string example)
    {
        PanelColors colors = Style.Colors;
        painter.AddRoundBox(touch.Area, touch.IsHovered && !touch.HasFocus ? colors.Hovered : colors.Field);
        painter.AddOutline(touch.Area, touch.IsHovered ? colors.Text : colors.Line);
        ScreenArea clip = painter.Clip;
        painter.Clip = clip.Intersect(inner with { Width = inner.Width + 1f });
        float top = MathF.Floor(inner.Center.Y - (Look.TextHeight / 2f));
        float left = inner.Left - state.Scroll;

        if (touch.HasFocus && state.Editor.HasMarked)
        {
            float start = left + Look.MeasureWidth(text.AsSpan(0, state.Editor.MarkedStart));
            float width = Look.MeasureWidth(text.AsSpan(state.Editor.MarkedStart, state.Editor.MarkedLength));
            painter.AddBox(new ScreenArea(start, top, width, Look.TextHeight), colors.Marked);
        }

        painter.AddText(text.Length == 0 ? example : text, new Vector2(left, top), text.Length == 0 ? colors.FaintText : colors.Text);
        long halfBlinks = (long)((time.StepNumber - state.LastActionStep) / (BlinkSeconds * StepsPerSecond));

        if (touch.HasFocus && halfBlinks % 2 == 0)
        {
            float cursor = left + Look.MeasureWidth(text.AsSpan(0, state.Editor.Cursor));
            painter.AddBox(new ScreenArea(cursor, top, Math.Max(1, Look.ToPixels(1.5f)), Look.TextHeight), colors.Text);
        }

        painter.Clip = clip;
        PaintFocus(touch);
    }

    /// <summary>What a field remembers from one step to the next.</summary>
    private sealed class FieldState
    {
        public TextEditor Editor { get; } = new();

        /// <summary>Whether it had the keyboard in the step before.</summary>
        public bool HasKeyboard { get; set; }

        /// <summary>Whether the text changed since the keyboard came or Enter was pressed.</summary>
        public bool HasEdited { get; set; }

        /// <summary>Whether Enter was pressed in this step.</summary>
        public bool WasEntered { get; set; }

        /// <summary>True after a double click, until the mouse button is let go.</summary>
        public bool IsMarkingWord { get; set; }

        /// <summary>What Escape brings back.</summary>
        public string TextBefore { get; set; } = "";

        /// <summary>The text of a number that is still being typed.</summary>
        public string Draft { get; set; } = "";

        /// <summary>The number that <see cref="Draft"/> was made from.</summary>
        public float? DraftOf { get; set; }

        /// <summary>How many pixels of a long text are hidden on the left, or above in a text of several lines.</summary>
        public float Scroll { get; set; }

        /// <summary>The lines of a text of several lines, or null for a field of one line.</summary>
        public TextLines? Lines { get; set; }

        /// <summary>The cursor can always be seen right after something was done.</summary>
        public long LastActionStep { get; set; }

        public void EndChange()
        {
            TextBefore = Editor.Text;
            HasEdited = false;
            Editor.ForgetSteps();
        }
    }

    /// <summary>What is different about a field.</summary>
    private readonly record struct FieldLook(string Example, int MostCharacters, float LeftSpace)
    {
        public float RightSpace { get; init; }
    }
}
