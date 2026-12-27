// 261226_code
// 261226_documentation
namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>
/// Leads through a conversation. It knows which line is said and what can be answered, but nothing about how the words appear.
/// </summary>
/// <remarks>The file must be free of the mistakes that <see cref="ConversationCheck"/> finds.</remarks>
internal sealed class Conversation
{
    private readonly ConversationFile file;
    private readonly Func<string, bool> hasFact;
    private readonly Action<string> addFact;

    /// <summary>The part that is being said, or null after the end.</summary>
    private ConversationPart? part;
    private int lineIndex;

    /// <summary>Begins the conversation, as the facts say.</summary>
    /// <param name="file">What can be said.</param>
    /// <param name="hasFact">Says whether a fact is set.</param>
    /// <param name="addFact">Sets a fact.</param>
    public Conversation(ConversationFile file, Func<string, bool> hasFact, Action<string> addFact)
    {
        this.file = file;
        this.hasFact = hasFact;
        this.addFact = addFact;
        Follow(file.Beginnings.First(beginning => beginning.IsOpen(hasFact)));
    }

    public bool IsOver => part is null;

    /// <summary>Gets the line that is said now, or null after the end.</summary>
    public ConversationLine? Line => part?.Lines[lineIndex];

    /// <summary>Gets what can be answered to this line. It is empty when it goes on without an answer.</summary>
    public IReadOnlyList<ConversationChoice> Choices { get; private set; } = [];

    /// <summary>Goes on to the next line, to the next part or to the end. When an answer is needed, nothing happens.</summary>
    public void GoOn()
    {
        if (part is null || Choices.Count > 0)
        {
            return;
        }

        if (lineIndex + 1 < part.Lines.Count)
        {
            lineIndex++;
            FindChoices(part);
        }
        else
        {
            GoTo(part.GoTo ?? ConversationFile.End);
        }
    }

    /// <summary>Gives an answer.</summary>
    /// <param name="choice">Its number in <see cref="Choices"/>, where 0 is the first one.</param>
    public void Choose(int choice)
    {
        Follow(Choices[choice]);
    }

    private void Follow(ConversationWay way)
    {
        GoTo(way.GoTo);
    }

    private void GoTo(string name)
    {
        lineIndex = 0;
        part = name == ConversationFile.End ? null : file.Parts[name];
        Choices = [];

        if (part is not null)
        {
            foreach (string fact in part.Sets ?? [])
            {
                addFact(fact);
            }

            FindChoices(part);
        }
    }

    private void FindChoices(ConversationPart current)
    {
        bool isLastLine = lineIndex == current.Lines.Count - 1;
        Choices = isLastLine ? [.. (current.Choices ?? []).Where(choice => choice.IsOpen(hasFact))] : [];
    }
}
