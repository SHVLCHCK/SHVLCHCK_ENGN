// 261227_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Saving;

/// <summary>
/// Remembers which lines this player has read, also over several stories and after a new beginning, so that only those can be skipped.
/// </summary>
internal sealed class ReadLines
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, int> parts;
    private bool hasChanged;

    public ReadLines(SafePlayerFiles files)
    {
        this.files = files;
        IReadOnlyDictionary<string, int> saved = files.Read(ReadLinesFile.FileName, ReadLinesFile.Format)?.Parts ?? new Dictionary<string, int>();
        parts = new Dictionary<string, int>(saved, StringComparer.Ordinal);
    }

    public bool WasRead(string scene, ConversationPlace place)
    {
        return place.Line < parts.GetValueOrDefault(GetKey(scene, place.Part));
    }

    /// <summary>Remembers a line. The lines of a part always follow each other, so all before it were read too.</summary>
    public void Remember(string scene, ConversationPlace place)
    {
        if (!WasRead(scene, place))
        {
            parts[GetKey(scene, place.Part)] = place.Line + 1;
            hasChanged = true;
        }
    }

    /// <summary>Writes the file when there is something new.</summary>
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
