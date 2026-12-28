// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Reading;

/// <summary>What the player does while reading, in one step.</summary>
/// <param name="Words">What the player does with the words and the choices. A click on a button of the row is not in it.</param>
/// <param name="Command">What the player asks for besides, or null.</param>
internal readonly record struct ReadingInput(ConversationInput Words, ReadingCommand? Command = null)
{
    /// <summary>Whether the button for reading is down, for opening a jar.</summary>
    public bool IsGoOnDown { get; init; }

    /// <summary>Whether the mouse button is down, for pulling the wax off a jar.</summary>
    public bool IsClickDown { get; init; }

    /// <summary>Whether the player wants to go on or finish the line.</summary>
    public bool IsPressed => Words.IsGoOnPressed || Words.IsClickPressed;
}
