// 261230_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>A quest on the page: what it is called, what it says now, and whether it is done.</summary>
/// <param name="Name">The name that the player sees.</param>
/// <param name="Says">The sentence of what to do now, or of the end.</param>
/// <param name="IsDone">Whether it is done, which puts it below the ones that are open.</param>
public readonly record struct QuestLine(string Name, string Says, bool IsDone = false);

/// <summary>What one step on the page with the quests did.</summary>
/// <param name="HasMoved">Whether the list scrolled, such as for a sound.</param>
/// <param name="IsLeaving">Whether the player wants to leave the page.</param>
public readonly record struct QuestsMenuResponse(bool HasMoved, bool IsLeaving);

/// <summary>
/// The page with what is open and what is done, in the style of the menus. It takes plain lines of text, so that it works with any list of
/// tasks, and scrolls with the mouse, the keys and a gamepad.
/// </summary>
/// <remarks>Make a new one each time the page opens. Draw it with <see cref="MenuPainter.Draw(Frame, QuestsMenu)"/>.</remarks>
public sealed class QuestsMenu
{
    private const int MostLinesOfASentence = 3;

    private readonly List<QuestRow> rows = [];
    private readonly float textScale;

    /// <summary>Creates the page.</summary>
    /// <param name="screen">Where its things are.</param>
    /// <param name="style">The style of the menus.</param>
    /// <param name="font">The font of the style, with which the sentences are split into lines.</param>
    /// <param name="quests">The quests, in the order in which they show. Open ones come first, whatever their order.</param>
    /// <param name="textSize">How large the player wants to read, or null for the normal size.</param>
    /// <exception cref="ShvlchckException">Thrown when the button is above the end of the list, or below the picture.</exception>
    public QuestsMenu(
        QuestsScreen screen, MenuStyle style, Font font, IReadOnlyList<QuestLine> quests, ReadingSize? textSize = null)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(quests);

        if (screen.ListTop + (screen.VisibleLines * screen.RowHeight) > screen.ButtonTop
            || screen.ButtonTop + screen.RowHeight > style.DesignHeight)
        {
            throw new ShvlchckException(
                MenuErrorCodes.MistakeInMenu,
                $"The page \"{screen.Heading}\" has its button above the end of the list, or below the picture. "
                    + "Make 'visibleLines' smaller, or move 'buttonTop'.");
        }

        Screen = screen;
        textScale = PlayerSettings.GetTextScale(textSize);
        Style = style.WithTextSize(textSize);
        AddRows(font, quests, isDone: false, screen.Texts.Open);
        AddRows(font, quests, isDone: true, screen.Texts.Done);
        Lines = new ScrollingList(Math.Max(1, (int)(screen.VisibleLines / textScale)), rows.Count);
    }

    /// <summary>Gets the button that leaves the page, in the picture of the menus.</summary>
    public MenuBox Button => new(Left, Screen.ButtonTop, Screen.RowWidth, RowHeight);

    internal QuestsScreen Screen { get; }

    internal MenuStyle Style { get; }

    internal ScrollingList Lines { get; }

    internal IReadOnlyList<QuestRow> Rows => rows;

    private float RowHeight => Screen.RowHeight * textScale;

    private float Left => (Style.DesignWidth - Screen.RowWidth) / 2f;

    /// <summary>Says what is wrong with a sentence on the page, so that a game can check its quests when it loads.</summary>
    /// <param name="screen">Where the things of the page are.</param>
    /// <param name="style">The style of the menus.</param>
    /// <param name="font">The font of the style.</param>
    /// <param name="sentence">The sentence.</param>
    /// <returns>What is wrong, or null when it fits at every text size.</returns>
    public static string? FindMistake(QuestsScreen screen, MenuStyle style, Font font, string sentence)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(sentence);

        if (!font.CanDraw(sentence))
        {
            return $"The font does not have all letters of \"{sentence}\".";
        }

        MenuStyle largest = style.WithTextSize(ReadingSize.Largest);
        int count = Split(screen, largest, font, sentence).Count;

        return count > MostLinesOfASentence
            ? $"\"{sentence}\" takes {count} lines on the page at the largest text size, and {MostLinesOfASentence} is the most. Make it shorter."
            : null;
    }

    /// <summary>Lets the player scroll and leave the page.</summary>
    /// <param name="input">The input of this step, with the actions of the menus.</param>
    /// <returns>What happened.</returns>
    public QuestsMenuResponse Step(InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return Step(MenuInput.Read(input), input.WheelTurn.Y);
    }

    /// <summary>Writes what the page shows into a report on the game.</summary>
    /// <param name="state">The report.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("questLines", rows.Count);
        state.Add("firstShownQuestLine", Lines.FirstVisible);
    }

    internal QuestsMenuResponse Step(in MenuInput input, float wheelTurn)
    {
        int before = Lines.FirstVisible;
        int way = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0) - Math.Sign(wheelTurn);

        if (way > 0 && Lines.HasMoreBelow)
        {
            Lines.Select(Lines.FirstVisible + Lines.VisibleLines);
        }
        else if (way < 0 && Lines.HasMoreAbove)
        {
            Lines.Select(Lines.FirstVisible - 1);
        }

        Vector2? clicked = input.IsClickPressed && input.Pointer is Vector2 pointer
            ? DesignFit.Create(Style.DesignWidth, Style.DesignHeight, input.ScreenSize).FromScreen(pointer)
            : null;
        bool isLeaving = input.IsSelectPressed || input.IsBackPressed || input.IsPausePressed
            || (clicked is Vector2 place && Button.Contains(place));
        return new QuestsMenuResponse(Lines.FirstVisible != before, isLeaving);
    }

    internal MenuBox GetRow(int index)
    {
        return new MenuBox(Left, Screen.ListTop + ((index - Lines.FirstVisible) * RowHeight), Screen.RowWidth, RowHeight);
    }

    private static IReadOnlyList<string> Split(QuestsScreen screen, MenuStyle style, Font font, string sentence)
    {
        return new Text(font, sentence)
        {
            LineHeight = style.Note.LineHeight,
            WrapWidth = screen.RowWidth - (3f * style.RowMargin),
        }.SplitIntoLines();
    }

    private void AddRows(Font font, IReadOnlyList<QuestLine> quests, bool isDone, string heading)
    {
        QuestLine[] shown = [.. quests.Where(quest => quest.IsDone == isDone)];

        if (shown.Length == 0)
        {
            return;
        }

        rows.Add(new QuestRow(heading, QuestRowKind.Heading, isDone));

        foreach (QuestLine quest in shown)
        {
            rows.Add(new QuestRow(quest.Name, QuestRowKind.Name, isDone));
            rows.AddRange(Split(Screen, Style, font, quest.Says).Select(line => new QuestRow(line, QuestRowKind.Says, isDone)));
        }
    }
}

/// <summary>What a line of the page is.</summary>
internal enum QuestRowKind
{
    Heading,

    Name,

    Says,
}

/// <summary>One line of the page.</summary>
internal readonly record struct QuestRow(string Text, QuestRowKind Kind, bool IsDone);
