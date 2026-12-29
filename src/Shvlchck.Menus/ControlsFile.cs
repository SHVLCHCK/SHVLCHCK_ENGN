// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>The keys and buttons that a player chose, as they are kept among the player's files.</summary>
/// <remarks>
/// It has only what differs from the game's <c>input.json</c>, so a new version of the game can still change everything else. The names
/// are texts and no enums, because one name that the game does not know must not make the whole file unreadable.
/// </remarks>
internal sealed record ControlsFile
{
    public const string FileName = "controls.json";

    public static DataFormat<ControlsFile> Format { get; } = new(
        "controls", version: 1, "The keys and buttons that a player chose.", MenusJson.Default.ControlsFile);

    [DataValue("The actions that the player changed, by their names in input.json.")]
    public required IReadOnlyDictionary<string, ChosenKeys> Actions { get; init; }
}

/// <summary>What does one action. A device that is left out has the controls of <c>input.json</c>.</summary>
internal sealed record ChosenKeys
{
    [DataValue("The keys, with the names of input.json.")]
    public IReadOnlyList<string>? Keyboard { get; init; }

    [DataValue("The mouse buttons, with the names of input.json.")]
    public IReadOnlyList<string>? Mouse { get; init; }

    [DataValue("The gamepad buttons, triggers and directions of sticks, with the names of input.json.")]
    public IReadOnlyList<string>? Gamepad { get; init; }

    public IReadOnlyList<string>? Get(ControlDevice device)
    {
        return device switch
        {
            ControlDevice.Keyboard => Keyboard,
            ControlDevice.Mouse => Mouse,
            _ => Gamepad,
        };
    }
}
