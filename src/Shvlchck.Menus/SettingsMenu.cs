// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What the player did on the page for settings during one step.</summary>
/// <param name="HasMoved">Whether something else is selected now, or a setting changed. This is the moment for a soft sound.</param>
/// <param name="HasChosen">Whether the player chose something, such as a line that is switched, or a new key.</param>
/// <param name="IsLeaving">Whether the player wants to leave the page. The game then shows what was there before.</param>
/// <param name="FolderToShow">
/// The folder with the player's files when the player wants to see it, and null in every other step. Give it to
/// <c>GameWindow.ShowFolder</c>.
/// </param>
public readonly record struct SettingsMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving, string? FolderToShow);

/// <summary>The page on which players change everything that they can set in a game.</summary>
/// <remarks>
/// Call <see cref="Step"/> in each step while the page is on the screen, and draw it with <see cref="MenuPainter.Draw(Graphics.Frame, SettingsMenu)"/>.
/// It changes and saves <see cref="SettingsKeeper.Current"/> by itself, and the game applies the settings in every step, so that each change
/// is seen and heard at once. The page for keys and buttons opens inside it, and it makes the game portable without help.<br/>
/// All texts follow the size that the player chose, also on this page.
/// </remarks>
public sealed class SettingsMenu
{
    private readonly SettingsKeeper settings;
    private readonly MenuStyle normalStyle;
    private readonly PlayerFiles? player;
    private readonly ControlsKeeper? controls;
    private readonly IReadOnlyList<SettingsRow> pageRows;
    private readonly IReadOnlyList<SettingsRow> answerRows;

    /// <summary>The list for the page and the one for the answers to a question. Only one of them is used at a time.</summary>
    private ScrollingList pageList;
    private ScrollingList answerList;

    /// <summary>What to do when the player answers yes, or null when the page asks nothing.</summary>
    private Action? askedFor;
    private string? question;

    /// <summary>What came of the last line that was chosen. It shows until another line is selected.</summary>
    private (string Text, bool IsWarning)? result;

    private PortableObstacle obstacle;

    /// <summary>True from the click on a bar until the button is released, wherever the mouse goes.</summary>
    private bool isDragging;

    /// <summary>Creates the page. Its first line is selected.</summary>
    /// <param name="settings">What keeps the settings.</param>
    /// <param name="screen">The lines, texts and places.</param>
    /// <param name="style">The sizes and colors that all menus of the game share, before the player's text size changes them.</param>
    /// <param name="player">
    /// The player's files, which a game gets as <c>start.PlayerFiles</c>. Only the lines <see cref="SettingsLineKind.SaveFolder"/> and
    /// <see cref="SettingsLineKind.Portable"/> need them.
    /// </param>
    /// <param name="controls">What keeps the keys and buttons. Only the line <see cref="SettingsLineKind.Keys"/> needs it.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the page has a mistake, such as a line without choices, or a line needs something that is missing here.
    /// </exception>
    public SettingsMenu(
        SettingsKeeper settings, SettingsScreen screen, MenuStyle style, PlayerFiles? player = null, ControlsKeeper? controls = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(style);

        if (FindMistake(screen, settings.Current, player, controls) is string mistake)
        {
            throw new ShvlchckException(MenuErrorCodes.MistakeInMenu, $"The page \"{screen.Heading}\" {mistake}");
        }

        this.settings = settings;
        this.player = player;
        this.controls = controls;
        Screen = screen;
        normalStyle = style;
        pageRows = SettingsRow.CreateList(screen);
        answerRows = SettingsRow.CreateAnswers(screen.Texts);
        Style = style.WithTextSize(settings.Current.TextSize);
        pageList = CreateList(pageRows.Count);
        answerList = CreateList(answerRows.Count);
        pageList.Select(1);
        LookForObstacle();
    }

    /// <summary>
    /// Gets the name of the selected line: the one that it has in <c>settings-page.json</c> as its setting or name, or "back". While the
    /// page asks a question, it is "yes" or "no".
    /// </summary>
    public string SelectedName => Rows[Lines.Selected].Name!;

    /// <summary>Gets the question that the page asks now, or null.</summary>
    public string? Question => question;

    /// <summary>Gets the page for keys and buttons while it is open inside this one, or null.</summary>
    public ControlsMenu? KeysPage { get; private set; }

    internal SettingsScreen Screen { get; }

    /// <summary>The sizes and colors with the text size that the player chose.</summary>
    internal MenuStyle Style { get; private set; }

    internal ScrollingList Lines => question is null ? pageList : answerList;

    internal IReadOnlyList<SettingsRow> Rows => question is null ? pageRows : answerRows;

    internal float RowHeight => Screen.RowHeight * settings.Current.TextScale;

    /// <summary>Lets the player use the page for one step.</summary>
    /// <param name="time">How long the step is.</param>
    /// <param name="input">What the player does. The game's <c>input.json</c> needs the same actions as for every menu.</param>
    /// <returns>
    /// What happened. The settings have already changed. They are saved at once, or, while the mouse button is held, once it is up.
    /// </returns>
    public SettingsMenuResponse Step(StepTime time, InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (KeysPage is not null)
        {
            return StepKeysPage(KeysPage, time, input);
        }

        MenuInput menuInput = MenuInput.Read(input);
        SettingsMenuResponse response = StepList(menuInput, input.WheelTurn.Y);

        // While the mouse drags a volume, it changes in almost every step.
        if (!menuInput.IsClickDown)
        {
            settings.Save();
        }

        return response;
    }

    /// <summary>Selects a line by its name, such as to continue where the player was.</summary>
    /// <param name="name">The name, as in <see cref="SelectedName"/>.</param>
    /// <exception cref="ArgumentException">Thrown when the page does not show such a line now.</exception>
    public void Select(string name)
    {
        Lines.Select(FindRow(name));
        result = null;
        isDragging = false;
    }

    /// <summary>Gives the area of a line, such as to click on it in a test.</summary>
    /// <param name="name">The name, as in <see cref="SelectedName"/>.</param>
    /// <returns>The area, in the unit of <see cref="MenuStyle.DesignWidth"/>. It is outside the list for a line that does not show now.</returns>
    /// <exception cref="ArgumentException">Thrown when the page does not show such a line now.</exception>
    public MenuBox GetRow(string name)
    {
        return GetRow(FindRow(name));
    }

    /// <summary>Gives the area of the bar in a line that has one.</summary>
    /// <param name="name">The name, as in <see cref="SelectedName"/>.</param>
    /// <returns>The area, in the unit of <see cref="MenuStyle.DesignWidth"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when the page does not show such a line now.</exception>
    public MenuBox GetSlider(string name)
    {
        return GetSlider(FindRow(name));
    }

    /// <summary>Adds what is selected and what the page says to what a game reports about itself.</summary>
    /// <param name="state">What the game adds the rest to.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (KeysPage is not null)
        {
            KeysPage.ReportState(state);
            return;
        }

        state.Add("selectedMenuItem", SelectedName);
        state.Add("question", question);
        state.Add("message", FindMessage()?.Text);
        state.Add("isPortable", player?.IsPortable == true);
    }

    internal MenuBox GetRow(int index)
    {
        return new MenuBox(
            (Style.DesignWidth - Screen.RowWidth) / 2f,
            GetListTop() + ((index - Lines.FirstVisible) * RowHeight),
            Screen.RowWidth,
            RowHeight);
    }

    internal MenuBox GetSlider(int index)
    {
        MenuBox row = GetRow(index);
        SliderStyle slider = Style.Slider;
        return new MenuBox(row.Right - slider.RightSpace - slider.Width, row.Center.Y - (slider.Height / 2f), slider.Width, slider.Height);
    }

    /// <summary>Gives the number that a bar shows, or null for a line without one.</summary>
    internal int? GetNumber(int index)
    {
        return Rows[index].Line is SettingsLine line ? SettingsValues.GetNumber(line, settings.Current) : null;
    }

    /// <summary>Gives the text at the left end of a row.</summary>
    internal string GetText(int index)
    {
        SettingsRow row = Rows[index];
        return IsAboutStopping(row.Line) ? Screen.Texts.Portable!.Stop : row.Text;
    }

    /// <summary>Gives the text at the right end of a row, or null when it has none.</summary>
    internal string? GetValue(int index)
    {
        if (Rows[index].Line is not SettingsLine line)
        {
            return null;
        }

        if (SettingsValues.GetSwitch(line, settings.Current) is bool isOn)
        {
            return isOn ? Style.On : Style.Off;
        }

        return GetNumber(index)?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            ?? line.Choices?.FirstOrDefault(choice => choice.Id == SettingsValues.GetChoice(line, settings.Current))?.Text;
    }

    internal bool HasChoices(int index)
    {
        return Rows[index].Line?.Choices is not null;
    }

    internal bool IsAvailable(int index)
    {
        return Rows[index].Line?.Setting != SettingsLineKind.Portable || obstacle == PortableObstacle.None;
    }

    /// <summary>Finds what the player has to know now, or null.</summary>
    internal (string Text, bool IsWarning)? FindMessage()
    {
        if (question is not null || result is not null)
        {
            return question is null ? result : null;
        }

        if (!IsAvailable(pageList.Selected))
        {
            return (DescribeObstacle(Screen.Texts.Portable!), true);
        }

        SettingsLine? line = Rows[pageList.Selected].Line;

        if (line?.Setting == SettingsLineKind.SaveFolder && player!.Folder.Length > 0)
        {
            return (NamePlaces(Screen.Texts.SaveFolder!), false);
        }

        string? note = IsAboutStopping(line) ? Screen.Texts.Portable!.StopNote : line?.Note;
        return note is null ? null : (note, false);
    }

    private static string? FindMistake(
        SettingsScreen screen, PlayerSettings current, PlayerFiles? player, ControlsKeeper? controls)
    {
        string? mistake = SettingsScreenCheck.FindMistakes(screen).FirstOrDefault();

        if (mistake is not null)
        {
            return mistake;
        }

        SettingsLine? unknown = screen.Lines.FirstOrDefault(line => line.Name is string name && current.Choices?.ContainsKey(name) != true);

        if (unknown is not null)
        {
            return $"has the line \"{unknown.Text}\", but 'choices' in {PlayerSettings.FileName} has no \"{unknown.Name}\". Add what a new "
                + "player gets.";
        }

        if (controls is null && screen.Lines.Any(line => line.Setting == SettingsLineKind.Keys))
        {
            return "has a line for keys, but the game gave it none. Give the SettingsMenu a ControlsKeeper.";
        }

        return player is null && screen.Lines.Any(line => line.Setting is SettingsLineKind.SaveFolder or SettingsLineKind.Portable)
            ? "has a line about the player's files, but the game did not give them. Give the SettingsMenu the PlayerFiles of its GameStart."
            : null;
    }

    /// <summary>Whether a line makes a portable game normal again.</summary>
    private bool IsAboutStopping(SettingsLine? line)
    {
        return line?.Setting == SettingsLineKind.Portable && player!.IsPortable;
    }

    private SettingsMenuResponse StepKeysPage(ControlsMenu keysPage, StepTime time, InputState input)
    {
        ControlsMenuResponse response = keysPage.Step(time, input);

        if (response.IsLeaving)
        {
            KeysPage = null;
        }

        return new SettingsMenuResponse(response.HasMoved, response.HasChosen, IsLeaving: false, FolderToShow: null);
    }

    private SettingsMenuResponse StepList(in MenuInput input, float wheelTurn)
    {
        (int Line, PlayerSettings Settings) before = (Lines.Selected, settings.Current);
        int? pointedLine = FindPointedLine(input);
        isDragging = isDragging && input.IsClickDown;

        if (!isDragging)
        {
            MoveSelection(input, wheelTurn, pointedLine);
        }

        if (Lines.Selected != before.Line)
        {
            result = null;
        }

        if (input.IsBackPressed || input.IsPausePressed)
        {
            return GoBack(hasMoved: Lines.Selected != before.Line);
        }

        bool isChosen = input.IsSelectPressed || (input.IsClickPressed && pointedLine is not null);
        ChangeWithKeysAndMouse(input, isChosen);
        string? folder = null;
        bool isLeaving = false;

        // A line with a bar cannot be chosen, and one that is not available only says why.
        bool hasChosen = isChosen && GetNumber(Lines.Selected) is null && IsAvailable(Lines.Selected);

        if (hasChosen)
        {
            (isLeaving, folder) = Choose(Rows[Lines.Selected]);
        }

        bool hasMoved = Lines.Selected != before.Line || settings.Current != before.Settings;
        FollowTextSize();
        return new SettingsMenuResponse(hasMoved, hasChosen, isLeaving, folder);
    }

    /// <summary>Leaves the question first, and then the page.</summary>
    private SettingsMenuResponse GoBack(bool hasMoved)
    {
        bool wasAsking = question is not null;
        StopAsking();
        return new SettingsMenuResponse(hasMoved, HasChosen: false, IsLeaving: !wasAsking, FolderToShow: null);
    }

    private void MoveSelection(in MenuInput input, float wheelTurn, int? pointedLine)
    {
        int steps = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0);

        if (steps != 0)
        {
            MoveTo(FindNextLine(steps, goesAround: true));
        }

        if (wheelTurn != 0f)
        {
            // Unlike the keys, the wheel stops at both ends.
            MoveTo(FindNextLine(-Math.Sign(wheelTurn), goesAround: false));
        }

        if (pointedLine is int line)
        {
            Lines.Select(line);
        }
    }

    /// <summary>Selects a line, and also shows the heading right above it.</summary>
    private void MoveTo(int line)
    {
        if (line > 0 && Rows[line - 1].IsHeading)
        {
            Lines.Select(line - 1);
        }

        Lines.Select(line);
    }

    /// <summary>Finds the next line that is no heading.</summary>
    private int FindNextLine(int direction, bool goesAround)
    {
        int line = Lines.Selected;

        do
        {
            line += direction;

            if (!goesAround && (line < 0 || line >= Rows.Count))
            {
                return Lines.Selected;
            }

            line = (line + Rows.Count) % Rows.Count;
        }
        while (Rows[line].IsHeading);

        return line;
    }

    /// <summary>Finds the line below a mouse that moved or clicked, or null. A mouse that rests does not take the selection back from the keys.</summary>
    private int? FindPointedLine(in MenuInput input)
    {
        if (!(input.HasMouseMoved || input.IsClickPressed) || FindPlace(input) is not Vector2 place)
        {
            return null;
        }

        for (int line = Lines.FirstVisible; line < Lines.FirstVisible + Lines.ShownCount; line++)
        {
            if (!Rows[line].IsHeading && GetRow(line).Contains(place))
            {
                return line;
            }
        }

        return null;
    }

    private Vector2? FindPlace(in MenuInput input)
    {
        return input.Pointer is Vector2 pixel
            ? DesignFit.Create(Style.DesignWidth, Style.DesignHeight, input.ScreenSize).FromScreen(pixel)
            : null;
    }

    /// <summary>Changes the setting of the selected line with the keys to the left and right, or by dragging its bar.</summary>
    private void ChangeWithKeysAndMouse(in MenuInput input, bool isChosen)
    {
        if (Rows[Lines.Selected].Line is not SettingsLine line)
        {
            return;
        }

        int change = (input.IsRightPressed ? 1 : 0) - (input.IsLeftPressed ? 1 : 0);

        if (GetNumber(Lines.Selected) is int number)
        {
            ChangeNumber(line, number, change, input, isClicked: isChosen && input.IsClickPressed);
        }
        else if (change != 0 && SettingsValues.GetSwitch(line, settings.Current) is not null)
        {
            settings.Current = SettingsValues.WithSwitch(line, settings.Current, isOn: change > 0);
        }
        else if (change != 0 && line.Choices is not null)
        {
            int place = Math.Clamp(FindChoice(line) + change, 0, line.Choices.Count - 1);
            settings.Current = SettingsValues.WithChoice(line, settings.Current, line.Choices[place].Id);
        }
    }

    private void ChangeNumber(SettingsLine line, int number, int change, in MenuInput input, bool isClicked)
    {
        MenuBox slider = GetSlider(Lines.Selected);
        Vector2? place = FindPlace(input);

        if (isClicked && place is Vector2 clicked)
        {
            // Only the left and right end count, because the bar is too thin to hit.
            isDragging = clicked.X >= slider.Left && clicked.X <= slider.Right;
        }

        if (isDragging && place is Vector2 dragged)
        {
            number = (int)MathF.Round(Math.Clamp((dragged.X - slider.Left) / slider.Width, 0f, 1f) * 100f);
        }
        else if (change == 0)
        {
            return;
        }

        settings.Current = SettingsValues.WithNumber(line, settings.Current, Math.Clamp(number + (change * Style.VolumeStep), 0, 100));
    }

    private int FindChoice(SettingsLine line)
    {
        string? chosen = SettingsValues.GetChoice(line, settings.Current);

        // A choice that this version of the game no longer has counts as the first one.
        return Math.Max(0, line.Choices!.ToList().FindIndex(choice => choice.Id == chosen));
    }

    /// <summary>Does what the selected row is for.</summary>
    private (bool IsLeaving, string? Folder) Choose(SettingsRow row)
    {
        if (row.Line is null)
        {
            return (ChooseRowWithoutLine(row), null);
        }

        switch (row.Line.Setting)
        {
            case SettingsLineKind.Keys:
                KeysPage = new ControlsMenu(controls!, Style);
                break;

            case SettingsLineKind.SaveFolder:
                return (false, player!.Folder);

            case SettingsLineKind.Portable:
                settings.Save();
                ChangePortable();
                break;

            case SettingsLineKind.OriginalSettings:
                Ask(Screen.Texts.OriginalSettingsQuestion!, ResetEverything);
                break;

            default:
                SwitchOrTakeNext(row.Line);
                break;
        }

        return (false, null);
    }

    /// <summary>Returns true when it leaves the page.</summary>
    private bool ChooseRowWithoutLine(SettingsRow row)
    {
        if (row.Name == SettingsRow.BackName)
        {
            return true;
        }

        Action? wanted = row.Name == SettingsRow.YesName ? askedFor : null;
        StopAsking();
        wanted?.Invoke();
        return false;
    }

    private void SwitchOrTakeNext(SettingsLine line)
    {
        if (SettingsValues.GetSwitch(line, settings.Current) is bool isOn)
        {
            settings.Current = SettingsValues.WithSwitch(line, settings.Current, !isOn);
        }
        else if (line.Choices is not null)
        {
            settings.Current = SettingsValues.WithChoice(
                line, settings.Current, line.Choices[(FindChoice(line) + 1) % line.Choices.Count].Id);
        }
    }

    private void Ask(string newQuestion, Action whenYes)
    {
        question = newQuestion;
        askedFor = whenYes;
        answerList.Select(0);
    }

    private void StopAsking()
    {
        question = null;
        askedFor = null;
    }

    private void ResetEverything()
    {
        settings.ResetAll();

        if (Screen.Lines.Any(line => line.Setting == SettingsLineKind.Keys))
        {
            controls!.ResetAll();
        }

        result = (Screen.Texts.OriginalSettingsDone!, false);
    }

    private void ChangePortable()
    {
        PortableTexts texts = Screen.Texts.Portable!;

        if (!player!.IsPortable)
        {
            ShowResult(player.MakePortable(), texts.Started);
        }
        else if (player.StopBeingPortable(canReplaceFiles: false) is PortableChange change and not PortableChange.NeedsAnswer)
        {
            ShowResult(change, texts.Stopped);
        }
        else
        {
            Ask(texts.ReplaceQuestion, () => ShowResult(player.StopBeingPortable(canReplaceFiles: true), texts.Stopped));
        }
    }

    private void ShowResult(PortableChange change, string message)
    {
        LookForObstacle();

        // When something new is in the way, the page says that instead.
        result = change == PortableChange.Done
            ? (NamePlaces(message), false)
            : obstacle == PortableObstacle.None ? (Screen.Texts.Portable!.Failed, true) : null;
    }

    private void LookForObstacle()
    {
        obstacle = Screen.Lines.Any(line => line.Setting == SettingsLineKind.Portable)
            ? player!.FindPortableObstacle()
            : PortableObstacle.None;
    }

    private string DescribeObstacle(PortableTexts texts)
    {
        return obstacle switch
        {
            PortableObstacle.HiddenPlace => texts.HiddenPlace,
            PortableObstacle.TemporaryPlace => texts.TemporaryPlace,
            PortableObstacle.CannotWrite => texts.CannotWrite,
            PortableObstacle.OtherGame => texts.OtherGame,
            PortableObstacle.HasFilesAlready => texts.HasFilesAlready,
            _ => texts.NotExported,
        };
    }

    private string NamePlaces(string text)
    {
        return text
            .Replace("{folder}", player!.Folder, StringComparison.Ordinal)
            .Replace("{archive}", Path.GetFileName(player.ArchivePath), StringComparison.Ordinal);
    }

    /// <summary>Lets this page grow and shrink at once when the player chooses another text size.</summary>
    private void FollowTextSize()
    {
        MenuStyle style = normalStyle.WithTextSize(settings.Current.TextSize);

        if (style != Style)
        {
            Style = style;
            pageList = CreateList(pageRows.Count, pageList.Selected);
            answerList = CreateList(answerRows.Count, answerList.Selected);
        }
    }

    private ScrollingList CreateList(int count, int selected = 0)
    {
        ScrollingList list = new(Math.Max(1, (int)(Screen.ListHeight / RowHeight)), count);
        list.Select(selected);
        return list;
    }

    /// <summary>The answers are at the bottom of the list, so that the question has room above them.</summary>
    private float GetListTop()
    {
        return question is null ? Screen.ListTop : Screen.ListTop + Screen.ListHeight - (answerRows.Count * RowHeight);
    }

    private int FindRow(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        int index = Rows.ToList().FindIndex(row => row.Name == name);
        return index >= 0 ? index : throw new ArgumentException($"The page does not show a line '{name}' now.", nameof(name));
    }
}
