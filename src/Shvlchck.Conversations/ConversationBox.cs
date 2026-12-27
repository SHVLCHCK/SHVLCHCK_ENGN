// 261227_code
// 261227_documentation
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

    /// <summary>Gets whether everything has appeared, and the button leads on.</summary>
    public bool IsWaitingForButton => !IsOver && (Text.IsWaiting || (Text.IsComplete && Choices.Count == 0));

    /// <summary>Gets whether more words appeared in the last step, which is when the speaker can be heard.</summary>
    public bool HasNewWords { get; private set; }

    /// <summary>Gets whether the small sign shows now that says that the button leads on. It blinks.</summary>
    public bool IsGoOnSignVisible => IsWaitingForButton && stepsOfWaiting / stepsOfBlink % 2 == 0;

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    public void Step(in ConversationInput input)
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

        stepsOfWaiting = IsWaitingForButton ? stepsOfWaiting + 1 : 0;
        ScrollingText before = Text;
        int lettersBefore = before.LettersShown;

        if (!input.IsGoOnPressed && !input.IsClickPressed)
        {
            Text.Step();
        }
        else if (Text.IsComplete)
        {
            conversation.GoOn();
            ShowLine();
        }
        else
        {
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
    [MemberNotNull(nameof(Text))]
    private void ShowLine()
    {
        Text words = new(font, conversation.Line?.Says ?? string.Empty) { LineHeight = style.Text.LineHeight, WrapWidth = style.GetTextWidth() };
        Text = new ScrollingText(words.SplitIntoLines(), style.VisibleLines, style.Typing, stepsPerSecond);
        SelectedChoice = 0;
        stepsOfWaiting = 0;
        stepsUntilChoosing = (int)MathF.Ceiling(style.Typing.SecondsBeforeChoosing * stepsPerSecond);
    }
}
