// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Voices;

/// <summary>
/// How words are spoken, for a data file such as <c>voices/words.json</c>. The words are written as in the voice editor's file, so
/// they can be copied from one to the other.
/// </summary>
public sealed record PronunciationsFile
{
    /// <summary>Every sound that a voice can make. A digit after it says how strongly it is spoken.</summary>
    internal const string SoundsPattern =
        "^ *(?:" + OneSound + ")(?: +(?:" + OneSound + "))* *$";

    internal const string SoundsMeaning =
        "sounds with spaces between them, such as Z AA1 M B IY0. The vowels are AA AE AH EH IH IY OW UH UW ER, and the others are "
            + "M N NG L R W Y V Z ZH DH F S SH TH H P B T D K G. 1 after a vowel is strong, 0 is weak";

    private const string OneSound =
        "(?:AA|AE|AH|EH|IH|IY|OW|UH|UW|ER|M|NG|N|L|R|W|Y|V|ZH|Z|DH|F|SH|S|TH|H|P|B|T|D|K|G)[0-9]?";

    /// <summary>Gets the format, for <see cref="GameData.Read"/>. Its schema is schemas/pronunciations.schema.json.</summary>
    /// <remarks><see cref="VoiceBank.Load"/> reads the files itself.</remarks>
    public static DataFormat<PronunciationsFile> Format { get; } =
        new("pronunciations", version: 1, "How the voices of a game say words.", VoiceDataJson.Default.PronunciationsFile);

    /// <summary>Gets the sounds of each word. Uppercase and lowercase letters in a word mean the same.</summary>
    [DataValue(
        "The words with their sounds, such as \"zombie\": \"Z AA1 M B IY0\".", Pattern = SoundsPattern, PatternMeaning = SoundsMeaning)]
    public required IReadOnlyDictionary<string, string> Pronunciations { get; init; }
}
