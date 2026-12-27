// 261226_code
// 261226_documentation
namespace Shvlchck.Conversations;

/// <summary>
/// Leads through a conversation. It knows which line is said and what can be answered, but nothing about how the words appear.
/// </summary>
/// <remarks>Most games give it to a <see cref="ConversationBox"/>, which calls everything here, and never do so themselves.</remarks>
public sealed class Conversation
{
    private readonly ConversationFile file;
    private readonly Func<string, bool> hasFact;
    private readonly Action<string> addFact;

    /// <summary>The part that is being said, or null after the end.</summary>
    private ConversationPart? part;
    private int lineIndex;

    /// <summary>Begins the conversation, as the facts say.</summary>
    /// <param name="file">What can be said, from <see cref="ConversationFile.LoadAll"/>, which finds its mistakes.</param>
    /// <param name="hasFact">Says whether a fact is set, such as <c>memory.HasFact</c> of a game that saves its facts.</param>
    /// <param name="addFact">Sets a fact, such as <c>memory.AddFact</c>. It is called again for a fact that is set already.</param>
    public Conversation(ConversationFile file, Func<string, bool> hasFact, Action<string> addFact)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(hasFact);
        ArgumentNullException.ThrowIfNull(addFact);
        this.file = file;
        this.hasFact = hasFact;
        this.addFact = addFact;
        Follow(file.Beginnings.First(beginning => beginning.IsOpen(hasFact)));
    }

    /// <summary>Gets whether the conversation has ended.</summary>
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
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no such choice now.</exception>
    public void Choose(int choice)
    {
        if (choice < 0 || choice >= Choices.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(choice), choice, $"There are {Choices.Count} choices now, and the first one is 0.");
        }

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
