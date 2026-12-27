// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>How fast the words appear, for data files.</summary>
public sealed record TypingSpeed
{
    /// <summary>Gets how many letters appear in one second.</summary>
    [DataValue("How many letters appear in one second.", Minimum = 1, Maximum = 10000)]
    public required float LettersPerSecond { get; init; }

    /// <summary>Gets how long it waits after the end of a sentence, in seconds.</summary>
    [DataValue("How long it waits after the end of a sentence, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsAfterSentence { get; init; }

    /// <summary>Gets how long a long text takes to scroll by one line, in seconds.</summary>
    [DataValue("How long a long text takes to scroll by one line, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsPerScrolledLine { get; init; }

    /// <summary>Gets how long the choices show before one can be chosen, in seconds.</summary>
    [DataValue(
        "How long the choices show before one can be chosen, in seconds. So nobody chooses by accident who only wants to read on.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsBeforeChoosing { get; init; }
}
