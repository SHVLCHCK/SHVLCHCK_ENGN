// 261226_code
// 261226_documentation
using System.Diagnostics.CodeAnalysis;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>What the player does in a conversation in one step.</summary>
/// <param name="IsGoOnPressed">Whether the button went down that shows the whole text, reads on and chooses.</param>
/// <param name="IsUpPressed">Whether the player goes to the choice above.</param>
/// <param name="IsDownPressed">Whether the player goes to the choice below.</param>
internal readonly record struct TalkInput(bool IsGoOnPressed, bool IsUpPressed = false, bool IsDownPressed = false);

/// <summary>A conversation as the player sees it: the words appear, a button leads on, and choices can be chosen. It draws nothing.</summary>
internal sealed class TalkBox
{
    private readonly Conversation conversation;
    private readonly TalkBoxStyle style;
    private readonly Font font;
    private readonly int stepsPerSecond;
    private int stepsUntilChoosing;

    /// <param name="conversation">The conversation, at its beginning.</param>
    /// <param name="style">The sizes and speeds.</param>
    /// <param name="font">The font, which decides where the lines end.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public TalkBox(Conversation conversation, TalkBoxStyle style, Font font, int stepsPerSecond)
    {
        this.conversation = conversation;
        this.style = style;
        this.font = font;
        this.stepsPerSecond = stepsPerSecond;
        ShowLine();
    }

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

    /// <summary>Gets for how many steps the text has been waiting for the button.</summary>
    public int StepsOfWaiting { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    public void Step(in TalkInput input)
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

        StepsOfWaiting = IsWaitingForButton ? StepsOfWaiting + 1 : 0;
        ScrollingText before = Text;
        int lettersBefore = before.LettersShown;

        if (!input.IsGoOnPressed)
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
    /// <param name="state">What to add it to.</param>
    public void ReportState(GameState state)
    {
        state.Add("who", Who);
        state.AddList("lines", Enumerable.Range(0, style.VisibleLines), (group, place) => group.Add("text", Text.GetVisibleLine(place)));
        state.Add("isWaitingForButton", IsWaitingForButton);
        state.AddList("choices", Choices.Index(), (group, choice) =>
        {
            group.Add("text", choice.Item.Text);
            group.Add("isSelected", choice.Index == SelectedChoice);
        });
    }

    private void StepChoices(in TalkInput input)
    {
        stepsUntilChoosing = Math.Max(0, stepsUntilChoosing - 1);
        int steps = (input.IsDownPressed ? 1 : 0) - (input.IsUpPressed ? 1 : 0);
        SelectedChoice = (SelectedChoice + steps + Choices.Count) % Choices.Count;

        if (input.IsGoOnPressed && stepsUntilChoosing == 0)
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
        StepsOfWaiting = 0;
        stepsUntilChoosing = (int)MathF.Ceiling(style.Typing.SecondsBeforeChoosing * stepsPerSecond);
    }
}
