// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>A way to a part of a conversation, for data files. Facts can close it.</summary>
public record ConversationWay
{
    /// <summary>Gets the facts that must all be set for this way to be open, or null for none.</summary>
    [DataValue(
        "The facts that must all be set for this way to be open.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Needs { get; init; }

    /// <summary>Gets the facts that close this way, or null for none.</summary>
    [DataValue(
        "The facts that close this way. It is open while none of them is set.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Unless { get; init; }

    /// <summary>Gets the name of the part that comes next, or <see cref="ConversationFile.End"/>.</summary>
    [DataValue("The name of the part that comes next, or 'end' to stop talking.")]
    public required string GoTo { get; init; }

    /// <summary>Says whether the way is open whatever the facts are.</summary>
    internal bool IsOpenAlways()
    {
        return Needs is not { Count: > 0 } && Unless is not { Count: > 0 };
    }

    /// <summary>Says whether the way is open now.</summary>
    /// <param name="hasFact">Says whether a fact is set.</param>
    internal bool IsOpen(Func<string, bool> hasFact)
    {
        return (Needs?.All(hasFact) ?? true) && !(Unless?.Any(hasFact) ?? false);
    }
}
