// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>What the player can ask a <see cref="SceneReader"/> for besides reading and choosing. It can also stand in a data file, such as for buttons.</summary>
[JsonConverter(typeof(DataEnumConverter<SceneCommand>))]
public enum SceneCommand
{
    /// <summary>Goes back to the last choice.</summary>
    GoBack,

    /// <summary>Shows everything that was said so far. The game opens a <see cref="SaidPage"/> for it, and the reader does nothing.</summary>
    ShowSaid,

    /// <summary>Skips what this player has read before, or stops skipping.</summary>
    Skip,

    /// <summary>Lets the story go on by itself, or stops that.</summary>
    ReadBySelf,
}

/// <summary>What the player does while reading, in one step.</summary>
/// <param name="Words">What the player does with the words and the choices. A click on a button of the game is not in it.</param>
/// <param name="Command">What the player asks for besides, or null.</param>
public readonly record struct SceneInput(ConversationInput Words, SceneCommand? Command = null)
{
    /// <summary>Gets whether the button for reading is down. Only an <see cref="ISceneTask"/> needs it, such as for something to hold.</summary>
    public bool IsGoOnDown { get; init; }

    /// <summary>Gets whether the mouse button is down. Only an <see cref="ISceneTask"/> needs it, such as for something to pull.</summary>
    public bool IsClickDown { get; init; }

    /// <summary>Gets whether the player wants to go on or finish the line.</summary>
    internal bool IsPressed => Words.IsGoOnPressed || Words.IsClickPressed;
}
