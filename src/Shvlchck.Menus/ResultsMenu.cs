// 261230_code
// 261230_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What happened on the page with results in one step.</summary>
/// <param name="HasMoved">Whether another list shows, or other lines of it. A game can play a sound then.</param>
/// <param name="IsLeaving">Whether the player leaves the page. Show the menu from before, or go on with the game.</param>
public readonly record struct ResultsMenuResponse(bool HasMoved, bool IsLeaving);

/// <summary>
/// A page with the best results in the style of the menus. It is used with the mouse, the keyboard or a gamepad.
/// </summary>
/// <remarks>
/// There are two kinds. The one with all lists opens from a menu: left and right show another list. The one from <see cref="AfterGame"/>
/// shows a single list with the new result marked, and says which place it has.<br/>
/// It knows only lines of text, so the results can come from anywhere, such as the library Shvlchck.Records.<br/>
/// Call <see cref="Step(InputState)"/> once in each step, and <see cref="MenuPainter.Draw(Shvlchck.Graphics.Frame, ResultsMenu)"/> to draw it.
/// </remarks>
public sealed class ResultsMenu
{
    private readonly IReadOnlyList<ResultsList> lists;
    private readonly float textScale;
    private readonly int? newPlace;

    /// <summary>Creates the page with all lists.</summary>
    /// <param name="screen">The places and texts of the page.</param>
    /// <param name="style">The sizes and colors of the menus, as they are in the file.</param>
    /// <param name="lists">The lists. There must be at least one.</param>
    /// <param name="textSize">The text size that the player chose, or null for the normal one.</param>
    /// <param name="shown">Which of the lists shows first.</param>
    /// <exception cref="ArgumentException">Thrown when there is no list.</exception>
    /// <exception cref="ShvlchckException">Thrown when the parts of the page do not fit below each other.</exception>
    public ResultsMenu(ResultsScreen screen, MenuStyle style, IReadOnlyList<ResultsList> lists, ReadingSize? textSize = null, int shown = 0)
        : this(screen, style, lists, textSize, shown, newPlace: null, message: null)
    {
    }

    private ResultsMenu(
        ResultsScreen screen, MenuStyle style, IReadOnlyList<ResultsList> lists, ReadingSize? textSize, int shown, int? newPlace, string? message)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(lists);

        if (lists.Count == 0)
        {
            throw new ArgumentException("There is no list to show. Give at least one, which can be empty.", nameof(lists));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(shown);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(shown, lists.Count);

        if (FindMistake(screen, style) is string mistake)
        {
            throw new ShvlchckException(MenuErrorCodes.MistakeInMenu, $"The page \"{screen.Heading}\" {mistake}");
        }

        Screen = screen;
        this.lists = lists;
        this.newPlace = newPlace;
        Message = message;
        Shown = shown;
        textScale = PlayerSettings.GetTextScale(textSize);
        Style = style.WithTextSize(textSize);
        Lines = CreateLines();
    }

    /// <summary>Gets which of the lists shows.</summary>
    public int Shown { get; private set; }

    /// <summary>Gets the list that shows.</summary>
    public ResultsList List => lists[Shown];

    /// <summary>Gets what the page says about the game that was just played, or null on the page with all lists.</summary>
    public string? Message { get; }

    /// <summary>Gets the button that leaves the page, in units of the menus.</summary>
    public MenuBox Button => new(Left, Screen.ButtonTop, Screen.RowWidth, RowHeight);

    internal ResultsScreen Screen { get; }

    internal MenuStyle Style { get; }

    /// <summary>Which lines show. No line is selected on this page, so the list only remembers how far it is scrolled.</summary>
    internal ScrollingList Lines { get; private set; }

    internal string ButtonText => Message is null ? Screen.Texts.Back : Screen.Texts.GoOn;

    internal bool HasSeveralLists => lists.Count > 1;

    private float RowHeight => Screen.RowHeight * textScale;

    private float Left => (Style.DesignWidth - Screen.RowWidth) / 2f;

    /// <summary>Creates the page for the end of a game, with its list and its place.</summary>
    /// <param name="screen">The places and texts of the page.</param>
    /// <param name="style">The sizes and colors of the menus, as they are in the file.</param>
    /// <param name="list">The list, with the new result in it.</param>
    /// <param name="value">The new result, ready to show.</param>
    /// <param name="place">The place of the new result, where 0 is the best, or null when it is not in the list.</param>
    /// <param name="textSize">The text size that the player chose, or null for the normal one.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ShvlchckException">Thrown when the parts of the page do not fit below each other.</exception>
    public static ResultsMenu AfterGame(
        ResultsScreen screen, MenuStyle style, ResultsList list, string value, int? place, ReadingSize? textSize = null)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(value);
        string pattern = place switch
        {
            null => screen.Texts.NoPlace,
            0 => screen.Texts.NewBest,
            _ => screen.Texts.NewPlace,
        };
        string message = WritePlace(pattern, place ?? 0).Replace("{value}", value, StringComparison.Ordinal);
        return new ResultsMenu(screen, style, [list], textSize, shown: 0, place, message);
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <returns>What happened.</returns>
    public ResultsMenuResponse Step(InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return Step(MenuInput.Read(input), input.WheelTurn.Y);
    }

    /// <summary>Writes down what shows, for the state report of the game.</summary>
    /// <param name="state">The report.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("resultsList", List.Name);
        state.Add("results", List.Lines.Count);
        state.Add("firstShownResult", Lines.FirstVisible);
        state.Add("message", Message);
    }

    /// <summary>Gives the box with the arrow to another list, in units of the menus.</summary>
    /// <param name="isNext">True for the arrow at the right, false for the one at the left.</param>
    /// <returns>The box. On a page with a single list, nothing is drawn there.</returns>
    public MenuBox GetArrow(bool isNext)
    {
        return new MenuBox(isNext ? Left + Screen.RowWidth - RowHeight : Left, Screen.NameTop, RowHeight, RowHeight);
    }

    internal ResultsMenuResponse Step(in MenuInput input, float wheelTurn)
    {
        (int List, int Line) before = (Shown, Lines.FirstVisible);
        Vector2? clicked = input.IsClickPressed && input.Pointer is Vector2 pointer
            ? DesignFit.Create(Style.DesignWidth, Style.DesignHeight, input.ScreenSize).FromScreen(pointer)
            : null;

        ShowOther(FindTurn(input, clicked));
        Scroll((input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0) - Math.Sign(wheelTurn));

        bool isLeaving = input.IsSelectPressed || input.IsBackPressed || input.IsPausePressed
            || (clicked is Vector2 place && Button.Contains(place));
        return new ResultsMenuResponse((Shown, Lines.FirstVisible) != before, isLeaving);
    }

    internal MenuBox GetRow(int index)
    {
        return new MenuBox(Left, Screen.ListTop + ((index - Lines.FirstVisible) * RowHeight), Screen.RowWidth, RowHeight);
    }

    internal MenuBox GetNameRow()
    {
        return new MenuBox(Left, Screen.NameTop, Screen.RowWidth, RowHeight);
    }

    internal bool IsNew(int index)
    {
        return index == newPlace;
    }

    internal static string WritePlace(string pattern, int index)
    {
        return pattern.Replace("{place}", (index + 1).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private static string? FindMistake(ResultsScreen screen, MenuStyle style)
    {
        if (screen.NameTop + screen.RowHeight > screen.ListTop)
        {
            return "has its list above the end of the line with its name. Make 'listTop' larger, or 'nameTop' smaller.";
        }

        if (screen.ListTop + (screen.VisibleLines * screen.RowHeight) > Math.Min(screen.MessageTop, screen.ButtonTop))
        {
            return "has its message or its button above the end of the list. Make 'visibleLines' smaller, or 'messageTop' and 'buttonTop' larger.";
        }

        return screen.ButtonTop + screen.RowHeight > style.DesignHeight
            ? "has its button below the picture. Make 'buttonTop' smaller."
            : null;
    }

    private int FindTurn(in MenuInput input, Vector2? clicked)
    {
        int turn = (input.IsRightPressed ? 1 : 0) - (input.IsLeftPressed ? 1 : 0);

        if (clicked is Vector2 place)
        {
            turn += (GetArrow(isNext: true).Contains(place) ? 1 : 0) - (GetArrow(isNext: false).Contains(place) ? 1 : 0);
        }

        return Math.Sign(turn);
    }

    /// <summary>Shows the next list or the one before. After the last one comes the first one.</summary>
    private void ShowOther(int turn)
    {
        if (turn != 0 && HasSeveralLists)
        {
            Shown = (Shown + turn + lists.Count) % lists.Count;
            Lines = CreateLines();
        }
    }

    private void Scroll(int lines)
    {
        if (lines > 0 && Lines.HasMoreBelow)
        {
            Lines.Select(Lines.FirstVisible + Lines.VisibleLines);
        }
        else if (lines < 0 && Lines.HasMoreAbove)
        {
            Lines.Select(Lines.FirstVisible - 1);
        }
    }

    private ScrollingList CreateLines()
    {
        ScrollingList created = new(Math.Max(1, (int)(Screen.VisibleLines / textScale)), List.Lines.Count);

        if (newPlace is int place && place < List.Lines.Count)
        {
            created.Select(place);
        }

        return created;
    }
}
