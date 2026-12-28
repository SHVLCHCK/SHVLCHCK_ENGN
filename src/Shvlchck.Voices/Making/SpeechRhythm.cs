// 261227_code
// 261227_documentation
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>Decides how long and how high each sound of a line is.</summary>
internal static class SpeechRhythm
{
    private const float StrongVowelLength = 1.25f;
    private const float WeakVowelLength = 0.6f;
    private const float VowelBeforeVoicedLength = 1.12f;
    private const float VowelBeforeUnvoicedLength = 0.88f;
    private const float LastVowelLength = 1.3f;
    private const float LastSoundLength = 1.1f;

    /// <summary>How far the pitch falls at the end of a statement and rises at a comma, compared with its fall through the phrase.</summary>
    private const float LastFallShare = 0.8f;

    private const float CommaRiseShare = 0.4f;

    /// <summary>How much lower a weak vowel is, compared with how much higher a strong one is.</summary>
    private const float WeakVowelShare = 0.3f;

    /// <summary>Tells the pitch of a word apart from other random numbers of the voice.</summary>
    private const int WordPitch = 7;

    /// <summary>Gets how long a step takes.</summary>
    public static float GetSeconds(ReadOnlySpan<SpeechStep> steps, int index, in VoiceProfile voice)
    {
        return steps[index].Kind switch
        {
            StepKind.Sound => voice.SoundSeconds * GetLength(steps, index),
            StepKind.WordGap => voice.WordGapSeconds,
            _ => voice.SentenceGapSeconds,
        };
    }

    /// <summary>Gets the pitch that a sound glides to, in hertz.</summary>
    public static float GetPitch(in SpeechStep step, in VoiceProfile voice)
    {
        uint random = VoiceMath.Hash(voice.Seed, step.Word, WordPitch) & 0xFFFF;
        float pitch = voice.PitchHertz * (1 + voice.PitchVariance * VoiceMath.ToUnit(random));
        pitch *= 1 + voice.Declination * (0.5f - step.PhraseProgress);

        if (step.Sound.IsVowel())
        {
            pitch *= step.Stress switch
            {
                Stress.Strong => 1 + voice.Accent,
                Stress.Weak => 1 - voice.Accent * WeakVowelShare,
                _ => 1,
            };
        }

        if (step.IsQuestion)
        {
            return pitch * (1 + voice.Glide * step.WordProgress);
        }

        return (step.IsPhraseEnd, step.Ending) switch
        {
            (true, PhraseEnding.Statement) => pitch * (1 - voice.Declination * LastFallShare * step.WordProgress),
            (true, PhraseEnding.Continue) => pitch * (1 + voice.Declination * CommaRiseShare * step.WordProgress),
            _ => pitch,
        };
    }

    /// <summary>
    /// Gets the length of a sound, compared with the voice's own. Strong vowels are longer, and so are all sounds of the last word. A
    /// vowel is shorter before a sound without a voice, such as t.
    /// </summary>
    private static float GetLength(ReadOnlySpan<SpeechStep> steps, int index)
    {
        SpeechStep step = steps[index];
        float length = SoundTarget.Get(step.Sound).Length;
        bool isVowel = step.Sound.IsVowel();

        if (isVowel)
        {
            length *= step.Stress switch
            {
                Stress.Strong => StrongVowelLength,
                Stress.Weak => WeakVowelLength,
                _ => 1,
            };

            if (index + 1 < steps.Length && steps[index + 1] is { Kind: StepKind.Sound } next && !next.Sound.IsVowel())
            {
                length *= SoundTarget.Get(next.Sound).Voicing > 0 ? VowelBeforeVoicedLength : VowelBeforeUnvoicedLength;
            }
        }

        if (step.IsPhraseEnd)
        {
            length *= isVowel ? LastVowelLength : LastSoundLength;
        }

        return length;
    }
}
