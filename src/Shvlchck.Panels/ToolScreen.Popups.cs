// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>What the keyboard goes to, and everything that covers other controls: open lists, questions and hints.</content>
public sealed partial class ToolScreen
{
    /// <summary>How long the mouse rests on a control before its hint appears, in seconds.</summary>
    private const float HintSeconds = 0.5f;

    /// <summary>How far from the mouse a hint is, in units.</summary>
    private const float HintDistance = 20f;

    /// <summary>Everything that is open, from the bottom up.</summary>
    private readonly List<OpenPopup> popups = [];

    /// <summary>The controls of the step before, because a program can ask for one before it describes them.</summary>
    private readonly List<ShownControl> shownBefore = [];

    /// <summary>The layer that is being described. 0 is the program itself, and each open thing is one higher.</summary>
    private int layer;

    /// <summary>The highest layer when the step began. Only this one gets the mouse and the keyboard.</summary>
    private int topLayer;

    /// <summary>What was being described when a popup began, to go on with afterwards.</summary>
    private readonly Stack<(int Layer, ScreenArea Clip, float Strength)> layersBelow = new();

    /// <summary>The control that the hint belongs to, or 0.</summary>
    private uint hintId;
    private long hintStep;
    private string? hint;
    private ScreenArea hintControl;
    private bool isHintForKeyboard;

    /// <summary>
    /// Asks the player something, in a box in the middle of the screen. Call it in every step until it gives an answer. Everything else
    /// waits meanwhile.
    /// </summary>
    /// <param name="name">Its name, which is not shown.</param>
    /// <param name="heading">The heading, such as "Save the changes?".</param>
    /// <param name="text">What the player has to know to decide.</param>
    /// <param name="answers">
    /// The buttons, with the usual answer first. The last one changes nothing, such as "Cancel", because the Escape key chooses it.
    /// </param>
    /// <returns>The index of the answer in the step in which it was given, or else null.</returns>
    public int? Question(string name, string heading, string text, IReadOnlyList<string> answers)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentOutOfRangeException.ThrowIfZero(answers.Count, nameof(answers));
        uint id = FindId(name);

        if (!IsOpen(id))
        {
            Open(id, isQuestion: true);
        }

        float width = Math.Min(Look.QuestionWidth, screenArea.Width - (2 * Look.Spacing));
        float inner = width - (2 * Look.AreaPadding);
        float buttons = 0f;

        foreach (string answer in answers)
        {
            buttons += FindButtonWidth(answer) + Look.Spacing;
        }

        bool isStacked = buttons - Look.Spacing > inner;
        float buttonHeight = isStacked ? (answers.Count * (Look.ControlHeight + Look.Spacing)) - Look.Spacing : Look.ControlHeight;
        float headingHeight = Look.MeasureWrapped(heading, inner, Lettering.Heading).Y;
        float textHeight = Look.MeasureWrapped(text, inner).Y;
        float height = headingHeight + textHeight + buttonHeight + (4 * Look.Spacing) + (2 * Look.AreaPadding);
        height = Math.Min(height, screenArea.Height);
        ScreenArea box = new(
            MathF.Round((screenArea.Width - width) / 2f), MathF.Round((screenArea.Height - height) / 2f), width, height);

        int? given = null;
        BeginPopup(id, box, "question", Style.Colors.Shade);
        AddWrappedText(heading, Style.Colors.Text, Lettering.Heading);
        AddWrappedText(text, Style.Colors.Text, Lettering.Normal);
        Current.Skip(Look.Spacing);

        if (!isStacked)
        {
            Current.Cut(AreaSide.Left, MathF.Max(0f, inner - buttons + Look.Spacing));
        }

        for (int index = 0; index < answers.Count; index++)
        {
            if (index > 0 && !isStacked)
            {
                SameLine();
            }

            nextWidth = isStacked ? inner : null;

            if (AddButton(answers[index], isOn: index == 0, ControlKind.Button))
            {
                given = index;
            }
        }

        EndPopup();

        if (given is null && topLayer == popups.Count && popups[^1].Id == id && keys.TakePress(EditingKey.Escape))
        {
            given = answers.Count - 1;
        }

        if (given is not null)
        {
            Close(id);
        }

        return given;
    }

    /// <summary>Shows a hint beside the mouse when it rests on the last control, or below the control when the keyboard is on it.</summary>
    /// <remarks>A control that cannot be used shows its hint too, so that it can say what has to happen first.</remarks>
    /// <param name="text">What the control does. A long text goes on in the next line.</param>
    public void Hint(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        bool isForKeyboard = last.HasFocus && isFocusShown;

        if (last.Id == 0 || last.IsHeld || !(last.IsHovered || last.IsDisabledUnderMouse || isForKeyboard))
        {
            return;
        }

        if (hintId != last.Id)
        {
            hintId = last.Id;
            hintStep = time.StepNumber;
        }

        hint = text;
        hintControl = last.Area;
        isHintForKeyboard = !last.IsHovered && !last.IsDisabledUnderMouse;
    }

    private bool IsOpen(uint id)
    {
        return FindPopup(id) >= 0;
    }

    private int FindPopup(uint id)
    {
        for (int index = 0; index < popups.Count; index++)
        {
            if (popups[index].Id == id)
            {
                return index;
            }
        }

        return -1;
    }

    private void Open(uint id, bool isQuestion)
    {
        popups.Add(new OpenPopup(id, isQuestion) { FocusBefore = focusId, LastStep = time.StepNumber });
    }

    /// <summary>Closes something and everything over it, and gives the keyboard back.</summary>
    private void Close(uint id)
    {
        int index = FindPopup(id);

        if (index < 0)
        {
            return;
        }

        focusId = popups[index].FocusBefore;
        isFocusAField = FindKind(focusId) == ControlKind.Field;
        popups.RemoveRange(index, popups.Count - index);
    }

    private void CloseWithClickBeside()
    {
        if (popups.Count == 0 || !wasMousePressed)
        {
            return;
        }

        OpenPopup top = popups[^1];

        if (!top.IsQuestion && !top.Area.IsEmpty && !top.Area.Contains(mouse))
        {
            Close(top.Id);

            // The click only closes. What is below it would surprise the player.
            wasMousePressed = false;
        }
    }

    /// <summary>Begins to describe what is in a popup. It is in a layer over everything else.</summary>
    private void BeginPopup(uint id, ScreenArea area, string name, Color? shade = null)
    {
        int index = FindPopup(id);
        popups[index].Area = area;
        popups[index].LastStep = time.StepNumber;

        if (!areas.TryGetValue(name, out Region? region))
        {
            region = new Region(ControlName.Hash(name, 0), name);
            areas.Add(name, region);
        }

        layersBelow.Push((layer, painter.Clip, painter.Strength));
        layer = index + 1;
        painter.SetLayer(layer);
        painter.Clip = screenArea;
        painter.Strength = 1f;

        if (shade is Color color)
        {
            painter.AddBox(screenArea, color);
        }

        painter.AddRoundBox(area, Style.Colors.Popup);
        painter.AddOutline(area, Style.Colors.Line);
        BeginRegion(region, area, Look.AreaPadding);
    }

    private void EndPopup()
    {
        EndRegion();
        (layer, painter.Clip, painter.Strength) = layersBelow.Pop();
        painter.SetLayer(layer);
    }

    /// <summary>The keys that no control took go to another control.</summary>
    private void MoveWithKeys()
    {
        for (int index = 0; index < keys.Now.Count; index++)
        {
            Keystroke keystroke = keys.Now[index];

            if (keystroke.Kind != KeystrokeKind.Key || !MoveWithKey(keystroke))
            {
                continue;
            }

            // A program that asks later, in the next step, must not see it.
            keys.RemoveAt(index);
            index--;
        }
    }

    private bool MoveWithKey(in Keystroke keystroke)
    {
        switch (keystroke.Key)
        {
            case EditingKey.Tab:
                MoveFocus(keystroke.HasShift ? -1 : 1);
                return true;
            case EditingKey.Left:
                return MoveFocusTowards(new Vector2(-1f, 0f));
            case EditingKey.Right:
                return MoveFocusTowards(new Vector2(1f, 0f));
            case EditingKey.Up:
                return MoveFocusTowards(new Vector2(0f, -1f));
            case EditingKey.Down:
                return MoveFocusTowards(new Vector2(0f, 1f));
            case EditingKey.Escape when popups.Count > 0 && !popups[^1].IsQuestion:
                Close(popups[^1].Id);
                isFocusShown = true;
                return true;
            default:
                return false;
        }
    }

    private void MoveFocus(int direction)
    {
        int usable = popups.Count;
        int current = controls.FindIndex(control => control.Id == focusId);
        int start = current >= 0 ? current : direction > 0 ? -1 : controls.Count;

        for (int step = 1; step <= controls.Count; step++)
        {
            int index = (((start + (direction * step)) % controls.Count) + controls.Count) % controls.Count;

            if (controls[index].Layer == usable)
            {
                SetFocus(controls[index], isShown: true);
                return;
            }
        }
    }

    /// <summary>Goes to the nearest control in a direction, in the same area.</summary>
    private bool MoveFocusTowards(Vector2 direction)
    {
        int current = controls.FindIndex(control => control.Id == focusId);

        if (current < 0)
        {
            return false;
        }

        ShownControl from = controls[current];
        ShownControl? nearest = null;
        float least = float.PositiveInfinity;

        foreach (ShownControl control in controls)
        {
            Vector2 way = control.Area.Center - from.Area.Center;
            float along = Vector2.Dot(way, direction);
            float beside = Math.Abs(Vector2.Dot(way, new Vector2(direction.Y, direction.X)));
            float distance = along + (2f * beside);

            // Something that is mostly beside it is not in that direction.
            if (control.Region == from.Region && control.Layer == from.Layer && along > 1f && distance < least
                && (direction.X == 0f || beside < from.Area.Height))
            {
                nearest = control;
                least = distance;
            }
        }

        if (nearest is ShownControl found)
        {
            SetFocus(found, isShown: true);
        }

        return nearest is not null;
    }

    private void SetFocus(in ShownControl control, bool isShown)
    {
        focusId = control.Id;
        revealId = control.Id;
        isFocusAField = control.Kind == ControlKind.Field;
        isFocusShown = isShown;
    }

    private ControlKind? FindKind(uint id)
    {
        foreach (ShownControl control in controls)
        {
            if (control.Id == id)
            {
                return control.Kind;
            }
        }

        return null;
    }

    private string? FindName(uint id)
    {
        foreach (ShownControl control in controls)
        {
            if (control.Id == id)
            {
                return control.Name;
            }
        }

        return null;
    }

    /// <summary>What the program no longer describes is closed.</summary>
    private void RemoveOldPopups()
    {
        for (int index = 0; index < popups.Count; index++)
        {
            if (popups[index].LastStep != time.StepNumber)
            {
                Close(popups[index].Id);
                return;
            }
        }
    }

    /// <summary>The keyboard cannot stay on a control that is gone or covered.</summary>
    private void KeepFocusSensible()
    {
        shownBefore.Clear();
        shownBefore.AddRange(controls);

        // A click on nothing takes the keyboard away from a field.
        if (wasMousePressed && !wasPressTaken && topLayer == popups.Count)
        {
            focusId = 0;
        }

        int usable = popups.Count;
        bool isThere = false;
        ShownControl? first = null;

        foreach (ShownControl control in controls)
        {
            isThere |= control.Id == focusId && control.Layer == usable;
            first ??= control.Layer == usable ? control : null;
        }

        if (isThere)
        {
            return;
        }

        if (usable > 0 && first is ShownControl opened)
        {
            SetFocus(opened, isFocusShown);
        }
        else if (usable == 0)
        {
            focusId = 0;
            isFocusAField = false;
        }
    }

    private void PaintHint()
    {
        string? text = hint;
        hint = null;

        if (text is null)
        {
            hintId = 0;
            return;
        }

        if (time.StepNumber - hintStep < HintSeconds * StepsPerSecond)
        {
            return;
        }

        int padding = Look.Padding;
        Vector2 inner = Look.MeasureWrapped(text, Math.Min(Look.QuestionWidth, screenArea.Width) - (2 * padding));
        Vector2 size = new(MathF.Ceiling(inner.X) + (2 * padding), inner.Y + padding);
        Vector2 place = isHintForKeyboard
            ? new Vector2(hintControl.Left, hintControl.Bottom + Look.Spacing)
            : mouse + new Vector2(0f, Look.ToPixels(HintDistance));

        // Near the bottom it goes above the mouse, so that it never covers what it explains.
        if (place.Y + size.Y > screenArea.Height)
        {
            place.Y = (isHintForKeyboard ? hintControl.Top : mouse.Y) - size.Y - Look.Spacing;
        }

        place.X = Math.Clamp(place.X, 0f, Math.Max(0f, screenArea.Width - size.X));
        place.Y = Math.Max(0f, place.Y);
        ScreenArea box = new(MathF.Round(place.X), MathF.Round(place.Y), size.X, size.Y);
        painter.SetLayer(popups.Count + 1);
        painter.Clip = screenArea;
        painter.Strength = 1f;
        painter.AddRoundBox(box, Style.Colors.Popup);
        painter.AddOutline(box, Style.Colors.Line);
        painter.AddText(
            text, new Vector2(box.Left + padding, box.Top + (padding / 2)), Style.Colors.Text, wrapWidth: MathF.Ceiling(inner.X) + 1f);
    }
}
