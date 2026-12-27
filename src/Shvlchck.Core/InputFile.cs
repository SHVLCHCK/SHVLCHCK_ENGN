// 261226_code
// 261226_documentation
namespace Shvlchck.Core;

/// <summary>The contents of <c>input.json</c>, which says how a player controls the game.</summary>
/// <remarks><see cref="GameData.ReadInputFile"/> reads it.</remarks>
public sealed record InputFile
{
    /// <summary>The name of the file in the data folder.</summary>
    public const string FileName = "input.json";

    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<InputFile> Format { get; } = new(
        "input", version: 1, "What a player can do in a game, and the keys and buttons for it.", EngineJson.Default.InputFile);

    /// <summary>Gets the keys, buttons and stick directions for each action.</summary>
    [DataValue(
        "The actions of the game, such as \"move-left\", each with the keys, buttons and stick directions that do it. The game's "
            + "code uses the names of the actions. A control can belong to several actions. To move freely in every direction with a "
            + "stick, use its four steering directions, such as gamepadLeftStickSteerLeft. They keep the exact direction of the stick. "
            + "The others, such as gamepadLeftStickLeft, ignore small movements to the side, which suits menus and moving along one line.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<InputControl>> Actions { get; init; }
}
