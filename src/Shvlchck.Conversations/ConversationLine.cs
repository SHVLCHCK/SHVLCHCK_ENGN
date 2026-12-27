// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>What one person says without a pause for the player, for data files.</summary>
public sealed record ConversationLine
{
    /// <summary>Gets the name of who speaks, or null when nobody does and the text only tells something.</summary>
    [DataValue(
        "The name of who speaks, as the player sees it. Without it, nobody speaks and the text only tells something.",
        Pattern = ConversationFile.TextPattern,
        PatternMeaning = ConversationFile.TextPatternMeaning)]
    public string? Who { get; init; }

    /// <summary>Gets the words.</summary>
    [DataValue(
        "The words. A text that is longer than the box scrolls on when the player presses the button.",
        Pattern = ConversationFile.TextPattern,
        PatternMeaning = ConversationFile.TextPatternMeaning)]
    public required string Says { get; init; }
}
