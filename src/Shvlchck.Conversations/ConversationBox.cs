// 261227_code
// 261228_documentation
using System.Diagnostics.CodeAnalysis;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Conversations;

/// <summary>A conversation as the player sees it: the words appear, a button leads on, and choices can be chosen. It draws nothing.</summary>
/// <remarks>
/// Call <see cref="Step"/> in each step until <see cref="IsOver"/> is true, and draw it with a <see cref="ConversationPainter"/>. The game
/// decides when a conversation begins and what stands still meanwhile.
/// </remarks>
public sealed class ConversationBox
{
    private readonly Conversation conversation;
    private readonly ConversationStyle style;
    private readonly Font font;
    private readonly int stepsPerSecond;
    private readonly int stepsOfBlink;
    private int stepsUntilChoosing;

    /// <summary>For how many steps the text has been waiting for the button.</summary>
    private int stepsOfWaiting;

    /// <summary>What is said, split into lines that fit.</summary>
    private IReadOnlyList<string> lines;

    /// <summary>Where each line of the text begins in what is said.</summary>
    private int[] lineStarts;

    /// <summary>Whether the words follow a voice. After the button was pressed, the rest of the text has its own speed.</summary>
    private bool isFollowingVoice;
    private bool wasButtonPressed;

    /// <summary>Begins to show a conversation.</summary>
    /// <param name="conversation">The conversation, at its beginning.</param>
    /// <param name="style">The sizes and speeds.</param>
    /// <param name="font">
    /// The font, which decides where the lines end. <see cref="Graphics.Font.Load"/> reads it with the name in
    /// <see cref="ConversationStyle.Font"/>.
    /// </param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    public ConversationBox(Conversation conversation, ConversationStyle style, Font font, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        this.conversation = conversation;
        this.style = style;
        this.font = font;
        this.stepsPerSecond = stepsPerSecond;
        stepsOfBlink = Math.Max(1, (int)MathF.Round(style.GoOnSign.SecondsOfBlink * stepsPerSecond));
        ShowLine();
    }

    /// <summary>Gets whether the conversation has ended, so that the game goes on.</summary>
    public bool IsOver => conversation.IsOver;

    /// <summary>Gets who speaks, or null when nobody does.</summary>
    public string? Who => conversation.Line?.Who;

    /// <summary>Gets the words as far as they have appeared.</summary>
    public ScrollingText Text { get; private set; }

    /// <summary>Gets the choices that show now. There are none before the whole text is there.</summary>
    public IReadOnlyList<ConversationChoice> Choices => Text.IsComplete ? conversation.Choices : [];

    /// <summary>Gets the number of the selected choice, where 0 is the first one.</summary>
    public int SelectedChoice { get; private set; }

    /// <summary>
    /// Gets whether the button leads on now: everything has appeared and there are no choices, or the space is full and more text follows.
    /// </summary>
    public bool IsWaitingForButton => !IsOver && ((Text.IsWaiting && !isFollowingVoice) || (Text.IsComplete && Choices.Count == 0));

    /// <summary>Gets whether more letters appeared in the last step, which is when the speaker can be heard.</summary>
    public bool HasNewWords { get; private set; }

    /// <summary>Gets whether the small sign shows now that says that the button leads on. It blinks.</summary>
    public bool IsGoOnSignVisible => IsWaitingForButton && stepsOfWaiting / stepsOfBlink % 2 == 0;

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="charactersSpoken">
    /// How many characters of the line a voice has begun to say, such as <c>CharactersBegun</c> of a <c>SpeechPlayer</c>, so that the
    /// words appear together with the voice. Null lets them appear at the speed of the style. When the player presses the button early,
    /// everything that fits appears at once, and the game should stop the voice.
    /// </param>
    public void Step(in ConversationInput input, int? charactersSpoken = null)
    {
        HasNewWords = false;

        if (IsOver)
        {
            return;
        }

        if (Choices.Count > 0)
        {
            StepChoices(input);
            return;
        }

        isFollowingVoice = charactersSpoken is not null && !wasButtonPressed;
        stepsOfWaiting = IsWaitingForButton ? stepsOfWaiting + 1 : 0;
        ScrollingText before = Text;
        int lettersBefore = before.LettersShown;

        if (!input.IsGoOnPressed && !input.IsClickPressed)
        {
            ShowMoreWords(charactersSpoken);
        }
        else if (Text.IsComplete)
        {
            conversation.GoOn();
            ShowLine();
        }
        else
        {
            wasButtonPressed = true;
            isFollowingVoice = false;
            Text.GoOn();
        }

        // A new line begins with no words at all.
        HasNewWords = Text == before && Text.LettersShown > lettersBefore;
    }

    /// <summary>Adds what the player sees to what a game reports about itself.</summary>
    /// <param name="state">What to add it to, such as <c>state.AddGroup("conversation")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("who", Who);
        state.AddList("lines", Enumerable.Range(0, style.VisibleLines), (group, place) => group.Add("text", Text.GetVisibleLine(place)));
        state.Add("isWaitingForButton", IsWaitingForButton);
        state.AddList("choices", Choices.Index(), (group, choice) =>
        {
            group.Add("text", choice.Item.Text);
            group.Add("isSelected", choice.Index == SelectedChoice);
        });
    }

    private void ShowMoreWords(int? charactersSpoken)
    {
        if (isFollowingVoice && charactersSpoken is int spoken)
        {
            Text.StepTo(CountCharactersInLines(spoken));
        }
        else
        {
            Text.Step();
        }
    }

    /// <summary>
    /// Counts how many of the first characters of what is said are in the lines. The spaces where a line was wrapped are in none.
    /// </summary>
    private int CountCharactersInLines(int spoken)
    {
        int count = 0;

        for (int line = 0; line < lineStarts.Length; line++)
        {
            count += Math.Clamp(spoken - lineStarts[line], 0, lines[line].Length);
        }

        return count;
    }

    private void StepChoices(in ConversationInput input)
    {
        stepsUntilChoosing = Math.Max(0, stepsUntilChoosing - 1);
        int steps = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0);
        SelectedChoice = (SelectedChoice + steps + Choices.Count) % Choices.Count;
        int? pointed = ConversationLayout.FindChoice(style, Choices.Count, input);

        if (pointed is int row && (input.HasMouseMoved || input.IsClickPressed))
        {
            SelectedChoice = row;
        }

        // A click beside the choices does nothing, so that nobody chooses by accident.
        bool isChoosing = input.IsGoOnPressed || (input.IsClickPressed && pointed is not null);

        if (isChoosing && stepsUntilChoosing == 0)
        {
            conversation.Choose(SelectedChoice);
            ShowLine();
        }
    }

    /// <summary>Begins to show the line that is said now. After the end there are no words.</summary>
    [MemberNotNull(nameof(Text), nameof(lines), nameof(lineStarts))]
    private void ShowLine()
    {
        string says = conversation.Line?.Says ?? string.Empty;
        lines = style.SplitIntoLines(font, says);
        lineStarts = FindLineStarts(says, lines);
        Text = new ScrollingText(lines, style.VisibleLines, style.Typing, stepsPerSecond);
        wasButtonPressed = false;
        isFollowingVoice = false;
        SelectedChoice = 0;
        stepsOfWaiting = 0;
        stepsUntilChoosing = (int)MathF.Ceiling(style.Typing.SecondsBeforeChoosing * stepsPerSecond);
    }

    /// <summary>Only spaces and line breaks are missing between two lines, so each one is the next place with the same words.</summary>
    private static int[] FindLineStarts(string says, IReadOnlyList<string> lines)
    {
        int[] starts = new int[lines.Count];
        int end = 0;

        for (int line = 0; line < starts.Length; line++)
        {
            starts[line] = says.IndexOf(lines[line], end, StringComparison.Ordinal);
            end = starts[line] + lines[line].Length;
        }

        return starts;
    }
}
