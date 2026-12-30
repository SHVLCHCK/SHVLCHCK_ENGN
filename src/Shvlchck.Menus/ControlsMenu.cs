// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What the player did on the page for keys and buttons during one step.</summary>
/// <param name="HasMoved">Whether something else is selected now. This is the moment for a soft sound.</param>
/// <param name="HasChosen">Whether the player chose something, such as a line or a new key.</param>
/// <param name="IsLeaving">Whether the player wants to leave the page. The game then shows what was there before.</param>
public readonly record struct ControlsMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving);

/// <summary>The page on which players see what each action is on the keyboard, the mouse and the gamepad, and choose something else.</summary>
/// <remarks>
/// Call <see cref="Step"/> in each step while the page is on the screen, and draw it with <see cref="MenuPainter.Draw(Graphics.Frame, ControlsMenu)"/>.
/// The new key takes the place of all that did the action on the same device. Escape cannot be chosen, because it leaves everything as it is,
/// and so does waiting. The actions that start with "menu-" never change, so nobody can lock themselves out.
/// </remarks>
public sealed class ControlsMenu
{
    /// <summary>Long enough to find a button, and short enough for somebody who has only a gamepad and changed their mind.</summary>
    private const float SecondsToPress = 8f;

    private readonly ControlsKeeper keeper;
    private readonly ScrollingList list;
    private readonly int resetAllLine;
    private readonly int backLine;
    private readonly float rowHeight;

    /// <summary>How long the page still waits for a key, or null when it does not.</summary>
    private float? secondsLeft;

    /// <summary>The key that was pressed last and cannot be, or null.</summary>
    private InputControl? refused;

    /// <summary>Creates the page. Its first line is selected.</summary>
    /// <param name="keeper">What keeps the choices, and has the page's texts and places.</param>
    /// <param name="style">The sizes and colors that all menus of the game share.</param>
    public ControlsMenu(ControlsKeeper keeper, MenuStyle style)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(style);
        this.keeper = keeper;
        Style = style;
        resetAllLine = Screen.Actions.Count;
        backLine = resetAllLine + 1;

        // Texts that are larger than the lines, because the player chose that, need higher lines, and then fewer of them fit.
        rowHeight = MathF.Max(Screen.RowHeight, style.Item.LineHeight);
        int visibleLines = Math.Max(1, (int)(Screen.VisibleLines * Screen.RowHeight / rowHeight));
        list = new ScrollingList(visibleLines, count: backLine + 1);
    }

    /// <summary>Gets the number of the selected line, where 0 is the first action. After the actions, there is one that resets everything and one that goes back.</summary>
    public int SelectedIndex => list.Selected;

    /// <summary>Gets whether the button at the end of the line is selected, which resets only this action.</summary>
    public bool IsResetSelected { get; private set; }

    /// <summary>Gets whether the page waits for a new key or button.</summary>
    public bool IsListening => secondsLeft is not null;

    internal ControlsScreen Screen => keeper.Screen;

    internal ChosenControls Controls => keeper.Controls;

    internal MenuStyle Style { get; }

    internal ScrollingList Lines => list;

    /// <summary>Gets whether the message is about something that the player should notice.</summary>
    internal bool IsMessageWarning => refused is not null || !IsListening;

    /// <summary>Lets the player use the page for one step.</summary>
    /// <param name="time">How long the step is.</param>
    /// <param name="input">What the player does. The game's <c>input.json</c> needs the same actions as for every menu.</param>
    /// <returns>What happened. New keys count from the next step on, and are kept already.</returns>
    public ControlsMenuResponse Step(StepTime time, InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return IsListening ? Listen(time.StepSeconds, input) : Move(MenuInput.Read(input), input.WheelTurn.Y);
    }

    /// <summary>Gives the area of a line, such as to click on it in a test.</summary>
    /// <param name="index">The number of the line, as in <see cref="SelectedIndex"/>.</param>
    /// <returns>The area, in the unit of <see cref="MenuStyle.DesignWidth"/>. It is outside the list for a line that does not show now.</returns>
    public MenuBox GetRow(int index)
    {
        return new MenuBox(
            (Style.DesignWidth - Screen.RowWidth) / 2f,
            Screen.ListTop + ((index - list.FirstVisible) * rowHeight),
            Screen.RowWidth,
            rowHeight);
    }

    /// <summary>Gives the area of the button that resets one action.</summary>
    /// <param name="index">The number of the line, as in <see cref="SelectedIndex"/>.</param>
    /// <returns>The area, in the unit of <see cref="MenuStyle.DesignWidth"/>.</returns>
    public MenuBox GetReset(int index)
    {
        MenuBox row = GetRow(index);
        return row with { Left = row.Right - Screen.ResetWidth, Width = Screen.ResetWidth };
    }

    /// <summary>Adds what is selected, and whether the page waits for a key, to what a game reports about itself.</summary>
    /// <param name="state">What the game adds the rest to.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("selectedMenuItem", list.Selected == backLine ? "back" : list.Selected == resetAllLine ? "resetAll" : SelectedAction.Action);
        state.Add("isResetSelected", IsResetSelected);
        state.Add("isListening", IsListening);
        keeper.ReportState(state.AddGroup("controls"));
    }

    /// <summary>Gives the area for the keys or buttons of one device.</summary>
    internal MenuBox GetCell(MenuBox row, ControlDevice device)
    {
        float width = (Screen.RowWidth - Screen.NameWidth - Screen.ResetWidth) / 3f;
        return row with { Left = row.Left + Screen.NameWidth + ((int)device * width), Width = width };
    }

    /// <summary>Gives the action of a line, or null for the last two lines.</summary>
    internal ChangeableAction? FindAction(int index)
    {
        return index < Screen.Actions.Count ? Screen.Actions[index] : null;
    }

    internal string GetText(int index)
    {
        return FindAction(index)?.Text ?? (index == resetAllLine ? Screen.Texts.ResetAll : Screen.Texts.Back);
    }

    internal bool IsChanged(int index)
    {
        return FindAction(index) is ChangeableAction action && Controls.IsChanged(action.Action);
    }

    internal DoubleUse? FindDoubleUse(int index)
    {
        return FindAction(index) is ChangeableAction action ? keeper.FindDoubleUse(action.Action) : null;
    }

    /// <summary>Says what the player has to know now, or null.</summary>
    /// <param name="canDraw">Says whether the font has a text.</param>
    internal string? DescribeMessage(Func<string, bool> canDraw)
    {
        ControlsTexts texts = Screen.Texts;

        if (refused is InputControl control)
        {
            return Fill(texts.NeededInMenus, "{control}", Controls.Describe(control, canDraw));
        }

        if (secondsLeft is float seconds)
        {
            string shownSeconds = MathF.Ceiling(seconds).ToString(CultureInfo.InvariantCulture);
            return Fill(Fill(texts.Press, "{action}", SelectedAction.Text), "{seconds}", shownSeconds);
        }

        if (FindDoubleUse(list.Selected) is not DoubleUse use)
        {
            return null;
        }

        string? other = Screen.Actions.FirstOrDefault(action => action.Action == use.OtherAction)?.Text;
        string message = other is null ? texts.UsedElsewhere : Fill(texts.UsedTwice, "{action}", other);
        return Fill(message, "{control}", Controls.Describe(use.Control, canDraw));
    }

    private ChangeableAction SelectedAction => Screen.Actions[list.Selected];

    private static string Fill(string text, string placeholder, string value)
    {
        return text.Replace(placeholder, value, StringComparison.Ordinal);
    }

    private ControlsMenuResponse Listen(float stepSeconds, InputState input)
    {
        secondsLeft -= stepSeconds;
        bool isChosen = false;

        if (input.WasFocusLost || input.PressedControl == InputControl.KeyEscape)
        {
            StopListening();
        }
        else if (input.PressedControl is InputControl pressed)
        {
            isChosen = keeper.Choose(SelectedAction.Action, pressed);
            refused = pressed;
            secondsLeft = SecondsToPress;
        }

        if (isChosen || secondsLeft <= 0f)
        {
            StopListening();
        }

        if (IsListening)
        {
            Controls.ListenInNextStep();
        }

        return new ControlsMenuResponse(HasMoved: false, isChosen, IsLeaving: false);
    }

    private void StopListening()
    {
        secondsLeft = null;
        refused = null;
    }

    private ControlsMenuResponse Move(in MenuInput input, float wheelTurn)
    {
        (int Line, bool IsReset) before = (list.Selected, IsResetSelected);
        int? pointedLine = MoveSelection(input, wheelTurn);
        bool hasMoved = before != (list.Selected, IsResetSelected);

        if (input.IsBackPressed || input.IsPausePressed)
        {
            return new ControlsMenuResponse(hasMoved, HasChosen: false, IsLeaving: true);
        }

        bool isChosen = input.IsSelectPressed || (input.IsClickPressed && pointedLine is not null);
        return new ControlsMenuResponse(hasMoved, isChosen, IsLeaving: isChosen && UseSelected());
    }

    /// <summary>Follows the keys and the mouse. Gives the line below the mouse, or null.</summary>
    private int? MoveSelection(in MenuInput input, float wheelTurn)
    {
        int steps = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0);

        if (steps != 0)
        {
            list.MoveBy(steps);
            IsResetSelected = false;
        }

        if (wheelTurn != 0f)
        {
            // Unlike the keys, the wheel stops at both ends.
            list.Select(Math.Clamp(list.Selected - Math.Sign(wheelTurn), 0, list.Count - 1));
            IsResetSelected = false;
        }

        if (input.IsRightPressed || input.IsLeftPressed)
        {
            IsResetSelected = input.IsRightPressed && IsChanged(list.Selected);
        }

        return FollowMouse(input);
    }

    private int? FollowMouse(in MenuInput input)
    {
        if (input.Pointer is not Vector2 pixel || !(input.HasMouseMoved || input.IsClickPressed))
        {
            return null;
        }

        Vector2 place = DesignFit.Create(Style.DesignWidth, Style.DesignHeight, input.ScreenSize).FromScreen(pixel);

        for (int line = list.FirstVisible; line < list.FirstVisible + list.ShownCount; line++)
        {
            if (GetRow(line).Contains(place))
            {
                IsResetSelected = IsChanged(line) && GetReset(line).Contains(place);
                list.Select(line);
                return line;
            }
        }

        return null;
    }

    /// <summary>Does what is selected. Returns true when it leaves the page.</summary>
    private bool UseSelected()
    {
        if (list.Selected == resetAllLine)
        {
            keeper.ResetAll();
        }
        else if (IsResetSelected)
        {
            keeper.Reset(SelectedAction.Action);
            IsResetSelected = false;
        }
        else if (list.Selected < resetAllLine)
        {
            secondsLeft = SecondsToPress;
            Controls.ListenInNextStep();
        }

        return list.Selected == backLine;
    }
}
