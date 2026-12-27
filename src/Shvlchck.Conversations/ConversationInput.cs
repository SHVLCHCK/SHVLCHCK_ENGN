// 261226_code
// 261226_documentation
namespace Shvlchck.Conversations;

/// <summary>What the player does in a conversation in one step.</summary>
/// <param name="IsGoOnPressed">Whether the button went down that shows the whole text, reads on and chooses.</param>
/// <param name="IsUpPressed">Whether the player goes to the choice above.</param>
/// <param name="IsDownPressed">Whether the player goes to the choice below.</param>
public readonly record struct ConversationInput(bool IsGoOnPressed, bool IsUpPressed = false, bool IsDownPressed = false);
