// 261227_code
// 261227_documentation
using static Shvlchck.Voices.Speaking.SpeechSound;

namespace Shvlchck.Voices.Speaking;

/// <summary>The commonest short words, which the spelling rules get badly wrong. A pronunciation in a file replaces them.</summary>
internal static class ShortWords
{
    private static readonly Dictionary<string, SpeechSound[]>.AlternateLookup<ReadOnlySpan<char>> SoundsByWord =
        new Dictionary<string, SpeechSound[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["the"] = [DH, AH],
            ["a"] = [AH],
            ["i"] = [AA, IY],
            ["you"] = [Y, UW],
            ["of"] = [AH, V],
            ["to"] = [T, UW],
            ["do"] = [D, UW],
            ["who"] = [H, UW],
            ["are"] = [AA, R],
            ["he"] = [H, IY],
            ["she"] = [SH, IY],
            ["we"] = [W, IY],
            ["me"] = [M, IY],
            ["be"] = [B, IY],
            ["no"] = [N, OW],
            ["go"] = [G, OW],
            ["so"] = [S, OW],
            ["is"] = [IH, Z],
            ["was"] = [W, AH, Z],
            ["this"] = [DH, IH, S],
            ["that"] = [DH, AE, T],
            ["they"] = [DH, EH, IY],
            ["them"] = [DH, EH, M],
            ["then"] = [DH, EH, N],
            ["there"] = [DH, EH, R],
            ["one"] = [W, AH, N],
            ["two"] = [T, UW],
        }.GetAlternateLookup<ReadOnlySpan<char>>();

    public static bool TryFind(ReadOnlySpan<char> word, out SpeechSound[]? sounds)
    {
        return SoundsByWord.TryGetValue(word, out sounds);
    }
}
