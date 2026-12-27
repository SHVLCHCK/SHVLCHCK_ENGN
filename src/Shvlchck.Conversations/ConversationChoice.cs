// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>Something that the player can answer, for data files.</summary>
public sealed record ConversationChoice : ConversationWay
{
    /// <summary>Gets the answer.</summary>
    [DataValue(
        "The answer. It has to fit in one line.", Pattern = ConversationFile.TextPattern, PatternMeaning = ConversationFile.TextPatternMeaning)]
    public required string Text { get; init; }
}
