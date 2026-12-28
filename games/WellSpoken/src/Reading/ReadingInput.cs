// 261227_code
// 261227_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Games.WellSpoken.Reading;

/// <summary>What the player does while reading, in one step.</summary>
/// <param name="Words">What the player does with the words and the choices. A click on a button of the row is not in it.</param>
/// <param name="Command">What the player asks for besides, or null.</param>
internal readonly record struct ReadingInput(ConversationInput Words, Files.ReadingCommand? Command = null)
{
    /// <summary>Whether the player wants to go on or finish the line.</summary>
    public bool IsPressed => Words.IsGoOnPressed || Words.IsClickPressed;
}
