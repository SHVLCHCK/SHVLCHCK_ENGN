// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Speaking;

/// <summary>The sounds of speech that a voice can make, with their usual names. The vowels come first.</summary>
internal enum SpeechSound : byte
{
    /// <summary>The vowel in "father".</summary>
    AA,

    /// <summary>The vowel in "cat".</summary>
    AE,

    /// <summary>The vowel in "cut".</summary>
    AH,

    /// <summary>The vowel in "bed".</summary>
    EH,

    /// <summary>The vowel in "bit".</summary>
    IH,

    /// <summary>The vowel in "feet".</summary>
    IY,

    /// <summary>The vowel in "boat".</summary>
    OW,

    /// <summary>The vowel in "book".</summary>
    UH,

    /// <summary>The vowel in "boot".</summary>
    UW,

    /// <summary>The vowel in "bird". It is the last vowel.</summary>
    ER,

    M,
    N,

    /// <summary>The end of "sing".</summary>
    NG,

    L,
    R,
    W,
    Y,
    V,
    Z,

    /// <summary>The middle of "vision".</summary>
    ZH,

    /// <summary>The beginning of "the".</summary>
    DH,

    F,
    S,
    SH,

    /// <summary>The beginning of "thin".</summary>
    TH,

    H,
    P,
    B,
    T,
    D,
    K,
    G,
}

/// <summary>Questions about sounds.</summary>
internal static class SpeechSounds
{
    public static bool IsVowel(this SpeechSound sound)
    {
        return sound <= SpeechSound.ER;
    }
}
