// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>A few lines that follow each other, and what comes after them, for data files.</summary>
public sealed record ConversationPart
{
    /// <summary>Gets the facts that are set as soon as this part begins, or null for none.</summary>
    [DataValue(
        "The facts that are set as soon as this part begins.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Sets { get; init; }

    /// <summary>Gets what is said, one line after the other.</summary>
    [DataValue("What is said, one line after the other.")]
    public required IReadOnlyList<ConversationLine> Lines { get; init; }

    /// <summary>Gets what the player can answer after the last line, or null when the conversation goes on without an answer.</summary>
    [DataValue(
        "What the player can answer after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has "
            + "exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationChoice>? Choices { get; init; }

    /// <summary>Gets the name of the part that follows without an answer, or null when the player has to choose one or facts decide.</summary>
    [DataValue("The name of the part that follows without a choice, or 'end' to stop talking. A part has exactly one of 'choices', "
        + "'goTo' and 'ways'.")]
    public string? GoTo { get; init; }

    /// <summary>
    /// Gets where the conversation goes on when facts decide it and not the player, or null. The first way that is open counts.
    /// </summary>
    [DataValue(
        "Where the conversation goes on when facts decide it and not the player. The first one whose facts are right counts. The last one "
            + "has no 'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationWay>? Ways { get; init; }
}
