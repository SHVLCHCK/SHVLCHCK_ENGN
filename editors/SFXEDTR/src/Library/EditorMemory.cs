// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What the editor remembers about the person who uses it. It is in the player's folder and never in the library.</summary>
internal sealed record EditorMemory
{
    public const string FileName = "library.json";

    public static DataFormat<EditorMemory> Format { get; } = new(
        "library", version: 1, "What SFXEDTR remembers.", EditorJson.Default.EditorMemory);

    [DataValue("The files of the effects that are favorites.")]
    public IReadOnlyList<string> Favorites { get; init; } = [];

    [DataValue("The files of the effects that this person made with the editor.")]
    public IReadOnlyList<string> Own { get; init; } = [];

    [DataValue("The folders of games outside the engine's folder into which effects were copied.")]
    public IReadOnlyList<string> GameFolders { get; init; } = [];

    [DataValue("Whether effects shake and flash less.")]
    public bool IsCalm { get; init; }

    [DataValue("Whether effects are heard.")]
    public bool HasSound { get; init; } = true;

    [DataValue("Whether a gamepad vibrates with the effects.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HasVibration { get; init; }

    /// <summary>Gets whether a gamepad vibrates. It does until somebody switches it off, also with a file that was saved earlier.</summary>
    [JsonIgnore]
    public bool Vibrates => HasVibration ?? true;
}
