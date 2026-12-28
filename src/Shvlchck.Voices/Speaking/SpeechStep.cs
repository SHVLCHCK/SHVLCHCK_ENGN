// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Speaking;

/// <summary>One step of a line that says real words: a sound or a pause.</summary>
internal record struct SpeechStep
{
    public StepKind Kind { get; set; }

    /// <summary>The sound, when it is one.</summary>
    public SpeechSound Sound { get; set; }

    /// <summary>How strongly the sound is spoken, when it is a vowel.</summary>
    public Stress Stress { get; set; }

    /// <summary>Which word of the text it belongs to, counted from 0.</summary>
    public int Word { get; set; }

    /// <summary>Where that word, or the character of the pause, begins in the text.</summary>
    public int TextStart { get; set; }

    /// <summary>How far through its word the sound is, from 0 to 1.</summary>
    public float WordProgress { get; set; }

    /// <summary>Whether a question mark follows its word directly.</summary>
    public bool IsQuestion { get; set; }

    /// <summary>How far through its phrase the step is, from 0 to 1. A phrase is what stands between two marks.</summary>
    public float PhraseProgress { get; set; }

    /// <summary>How the phrase ends.</summary>
    public PhraseEnding Ending { get; set; }

    /// <summary>Whether it is a sound of the last word of its phrase, which is drawn out.</summary>
    public bool IsPhraseEnd { get; set; }
}

/// <summary>What a step is.</summary>
internal enum StepKind : byte
{
    Sound,

    /// <summary>The pause between two words.</summary>
    WordGap,

    /// <summary>The pause at a mark such as a comma or a full stop.</summary>
    SentenceGap,
}

/// <summary>How strongly a vowel is spoken.</summary>
internal enum Stress : byte
{
    /// <summary>Short, quiet and nearly "uh", as the beginning of "about".</summary>
    Weak,

    Normal,

    /// <summary>Longer, louder and higher than the others.</summary>
    Strong,
}

/// <summary>How a phrase ends, which decides where the pitch goes.</summary>
internal enum PhraseEnding : byte
{
    /// <summary>The pitch falls.</summary>
    Statement,

    /// <summary>The pitch rises.</summary>
    Question,

    /// <summary>After a comma, a colon or a semicolon, the pitch stays up a little, because more is to come.</summary>
    Continue,
}
