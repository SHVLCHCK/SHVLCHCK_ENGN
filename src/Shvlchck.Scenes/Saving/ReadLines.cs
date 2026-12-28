// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>
/// Remembers which lines this player has read, also over several stories and after a new beginning, so that only those can be skipped.
/// </summary>
/// <remarks>It keeps them in the player's file <c>read-lines.json</c>. A part keeps what was read of it as long as its name stays.</remarks>
public sealed class ReadLines
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, int> parts;
    private bool hasChanged;

    /// <summary>Reads what the player has read before.</summary>
    /// <param name="files">The files of the player. A damaged file counts as a new player.</param>
    public ReadLines(SafePlayerFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        this.files = files;
        IReadOnlyDictionary<string, int> saved = files.Read(ReadLinesFile.FileName, ReadLinesFile.Format)?.Parts ?? new Dictionary<string, int>();
        parts = new Dictionary<string, int>(saved, StringComparer.Ordinal);
    }

    /// <summary>Says whether a line was read.</summary>
    /// <param name="scene">The name of the scene.</param>
    /// <param name="place">The line.</param>
    /// <returns>True when it was read.</returns>
    public bool WasRead(string scene, ConversationPlace place)
    {
        return place.Line < parts.GetValueOrDefault(GetKey(scene, place.Part));
    }

    /// <summary>Remembers a line. The lines of a part always follow each other, so all before it were read too.</summary>
    /// <param name="scene">The name of the scene.</param>
    /// <param name="place">The line.</param>
    public void Remember(string scene, ConversationPlace place)
    {
        if (!WasRead(scene, place))
        {
            parts[GetKey(scene, place.Part)] = place.Line + 1;
            hasChanged = true;
        }
    }

    /// <summary>Writes the file when there is something new. Call it when <see cref="SceneReader.IsTimeToSave"/> is true.</summary>
    public void Save()
    {
        if (hasChanged)
        {
            hasChanged = false;
            files.Write(ReadLinesFile.FileName, new ReadLinesFile { Parts = parts }, ReadLinesFile.Format);
        }
    }

    private static string GetKey(string scene, string part)
    {
        return $"{scene}|{part}";
    }
}
