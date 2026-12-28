// 261227_code
// 261227_documentation
using static Shvlchck.Voices.Speaking.SpeechSound;
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>Knows how open a mouth is for a sound, and moves it from one to the next.</summary>
internal static class MouthShapes
{
    private const float WeakVowelShare = 0.7f;
    private const float AnyConsonant = 0.2f;
    private const float AnyDigit = 0.4f;

    /// <summary>How long a mouth takes to get from one shape to another, in seconds.</summary>
    private const float SecondsToMove = 0.05f;

    /// <summary>Gets how open the mouth is for a sound, from 0 for closed to 1.</summary>
    public static float GetOpenness(SpeechSound sound, Stress stress)
    {
        float openness = sound switch
        {
            AA => 1f,
            AE => 0.9f,
            EH => 0.7f,
            OW => 0.7f,
            AH => 0.6f,
            ER => 0.45f,
            IH => 0.45f,
            UH => 0.4f,
            IY => 0.35f,
            UW => 0.3f,
            L or R or H => 0.3f,
            F or V => 0.1f,
            M or B or P => 0f,
            _ => AnyConsonant,
        };
        return sound.IsVowel() && stress == Stress.Weak ? openness * WeakVowelShare : openness;
    }

    /// <summary>Gets how open the mouth is for a letter or digit that is murmured.</summary>
    public static float GetOpenness(char letter)
    {
        return char.ToLowerInvariant(letter) switch
        {
            'a' => 1f,
            'e' => 0.7f,
            'o' => 0.7f,
            'i' => 0.45f,
            'y' => 0.4f,
            'u' => 0.35f,
            'm' or 'b' or 'p' => 0f,
            >= '0' and <= '9' => AnyDigit,
            _ => AnyConsonant,
        };
    }

    /// <summary>Gets how open the mouth is at a moment of a line.</summary>
    /// <param name="parts">The parts of the line.</param>
    /// <param name="index">The part that is heard.</param>
    /// <param name="position">The sample that is heard.</param>
    /// <param name="samplesPerSecond">The sample rate.</param>
    public static float GetOpenness(ReadOnlySpan<LinePart> parts, int index, int position, int samplesPerSecond)
    {
        LinePart part = parts[index];
        float from = index > 0 ? FindPrevious(parts, index) : 0;
        float samplesToMove = MathF.Min(SecondsToMove * samplesPerSecond, part.Length);
        float openness = VoiceMath.Mix(from, part.Openness, Soften((position - part.Start) / samplesToMove));

        // The mouth is closed when the line ends, so that it does not snap shut.
        float samplesLeft = parts[^1].End - position;
        return openness * Soften(samplesLeft / (SecondsToMove * samplesPerSecond));
    }

    /// <summary>A part without a length, such as a quotation mark, does not move the mouth.</summary>
    private static float FindPrevious(ReadOnlySpan<LinePart> parts, int index)
    {
        for (int previous = index - 1; previous >= 0; previous--)
        {
            if (parts[previous].Length > 0)
            {
                return parts[previous].Openness;
            }
        }

        return 0;
    }

    private static float Soften(float share)
    {
        float limited = Math.Clamp(share, 0, 1);
        return limited * limited * (3 - (2 * limited));
    }
}
