// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What the editor remembers about the person who uses it. It is in the player's folder and never in the library.</summary>
internal sealed record ImageMemory
{
    public const string FileName = "games.json";

    public static DataFormat<ImageMemory> Format { get; } = new(
        "image-memory", version: 1, "What IMGEDTR remembers.", EditorJson.Default.ImageMemory);

    [DataValue("The data folders of games outside the engine's folder into which pictures were copied.")]
    public IReadOnlyList<string> GameFolders { get; init; } = [];
}
