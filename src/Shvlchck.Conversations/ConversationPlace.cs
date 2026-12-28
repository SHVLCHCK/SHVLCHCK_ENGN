// 261227_code
// 261227_documentation
namespace Shvlchck.Conversations;

/// <summary>A line of a conversation, such as to go on there in a saved game.</summary>
/// <param name="Part">The name of the part.</param>
/// <param name="Line">Which line of the part, where 0 is the first one.</param>
public readonly record struct ConversationPlace(string Part, int Line);
