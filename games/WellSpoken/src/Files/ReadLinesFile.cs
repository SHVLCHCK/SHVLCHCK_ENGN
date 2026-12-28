// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>Which lines this player has read, in any story. It is a file of the player and not of the game.</summary>
internal sealed record ReadLinesFile
{
    public const string FileName = "read-lines.json";

    public static DataFormat<ReadLinesFile> Format { get; } = new(
        "read-lines", version: 1, "Which lines the player has read.", WellSpokenJson.Default.ReadLinesFile);

    [DataValue("How many lines were read of each part, by the file of the scene and the name of the part.", Minimum = 0, Maximum = 100000)]
    public required IReadOnlyDictionary<string, int> Parts { get; init; }
}
