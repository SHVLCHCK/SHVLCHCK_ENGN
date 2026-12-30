// 261230_code
// 261226_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New;

/// <summary>The name of a new game, in each of the ways it is written.</summary>
/// <remarks>
/// The game's class is the name with Game after it, such as StarCatchGame. A name can end in Game too, such as MyGreatGame, whose class
/// is then MyGreatGameGame.
/// </remarks>
internal sealed partial class GameName
{
    /// <summary>A game's namespace ends with its name, which would hide the thing with the same name from the game's code.</summary>
    private static readonly string[] TakenNames =
    [
        "Array", "Audio", "Battle", "Camera", "Color", "Console", "Convert", "Core", "Enemy", "Engine", "Enum", "Environment", "Exception",
        "Fight", "Fighter", "File", "Font", "Frame", "Func", "Action", "Game", "Graphics", "Image", "Math", "Menu", "Mesh", "Music",
        "Object", "Path", "Platform", "Random",
        "Rules", "Shot", "Shvlchck", "Sound", "Sprite", "Story", "String", "System", "Task", "Text", "Texture", "Type", "Weapon",
    ];

    /// <exception cref="NewGameException">The name cannot be used.</exception>
    public GameName(string name)
    {
        if (!AllowedNames().IsMatch(name))
        {
            throw new NewGameException(
                $"'{name}' cannot be the name of a game. Start with an uppercase letter, and use only the letters A to Z and "
                    + "digits, such as StarCatch. The title that players see can be changed later.");
        }

        if (TakenNames.Contains(name))
        {
            throw new NewGameException($"'{name}' is already the name of something in C# or in the engine. Add a word, such as {name}Quest.");
        }

        Code = name;
        Title = WordStarts().Replace(name, " ");
        Id = Title.Replace(' ', '-').ToLowerInvariant();
    }

    /// <summary>The name in the code and of the folders, such as StarCatch.</summary>
    public string Code { get; }

    /// <summary>The name that players see, such as Star Catch.</summary>
    public string Title { get; }

    /// <summary>The name in game.json, such as star-catch.</summary>
    public string Id { get; }

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*\\z")]
    private static partial Regex AllowedNames();

    /// <summary>The places before an uppercase letter that follows a lowercase letter or a digit.</summary>
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordStarts();
}
