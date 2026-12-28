// 261227_code
// 261227_documentation
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>Murmurs a line: every letter and digit is one short sound. Nobody understands it, but it has the rhythm of the text.</summary>
/// <remarks>
/// It gives the same samples as the babble of the voice editor. Each letter strays from the voice's pitch by an amount that depends
/// on the voice, the letter and its place, so a line always sounds the same.
/// </remarks>
internal sealed class MurmurRenderer : LineRenderer
{
    private const float FirstBandwidth = 80;
    private const float SecondBandwidth = 120;

    /// <summary>The filters are quieter than the wave that goes into them.</summary>
    private const float VowelGain = 2.5f;

    /// <summary>The part of a letter in which it gets louder, and that in which it gets quieter.</summary>
    private const float FadeShare = 0.2f;

    /// <summary>How far the pitch rises before a question mark at least.</summary>
    private const float LeastQuestionBend = 0.3f;

    private readonly ReusableList<MurmurStep> steps = new(UsualParts);

    private Resonance first;
    private Resonance second;
    private uint noise;
    private float phase;
    private float pitch;
    private float bend;
    private float noiseAmount;
    private int partLength;

    /// <summary>Every letter fades out by itself.</summary>
    protected override float FadeSeconds => 0;

    protected override void AddParts(ReadOnlySpan<char> text, Pronunciations pronunciations)
    {
        steps.Clear();

        for (int place = 0; place < text.Length; place++)
        {
            char character = text[place];
            bool isSound = char.IsLetterOrDigit(character);
            steps.Add(new MurmurStep(character, isSound, place + 1 < text.Length && text[place + 1] == '?'));
            AddPart(place, GetSeconds(character, isSound), isSound ? MouthShapes.GetOpenness(character) : 0);
        }
    }

    protected override void StartPart(int index, int length)
    {
        MurmurStep step = steps[index];

        if (!step.IsSound)
        {
            return;
        }

        uint hash = VoiceMath.Hash(Voice.Seed, index, step.Character);
        pitch = Voice.PitchHertz * (1 + Voice.PitchVariance * VoiceMath.ToUnit(hash & 0xFFFF));
        bend = step.IsQuestion ? MathF.Max(Voice.Glide, LeastQuestionBend) : Voice.Glide * VoiceMath.ToUnit(hash >> 16);
        (float firstHertz, float secondHertz, bool isConsonant) = GetResonances(step.Character);
        noiseAmount = Math.Min(1, Voice.Breath * (isConsonant ? 1 + 2 * Voice.ConsonantHiss * Voice.ConsonantHiss : 1));
        first = default;
        first.Tune(firstHertz, FirstBandwidth, SamplesPerSecond);
        second = default;
        second.Tune(secondHertz, SecondBandwidth, SamplesPerSecond);
        noise = hash | 1;
        phase = 0;
        partLength = length;
    }

    protected override void RenderPart(int index, int partOffset, int lineOffset, Span<short> samples)
    {
        if (!steps[index].IsSound)
        {
            samples.Clear();
            return;
        }

        for (int sample = 0; sample < samples.Length; sample++)
        {
            samples[sample] = VoiceMath.ToSample(GetNext((partOffset + sample + 0.5f) / partLength));
        }
    }

    /// <summary>Makes one sample.</summary>
    /// <param name="progress">How far through the letter it is, from 0 to 1.</param>
    private float GetNext(float progress)
    {
        phase += pitch * (1 + bend * (progress - 0.5f)) / SamplesPerSecond;
        phase -= MathF.Floor(phase);
        float wave = VoiceMath.GetWave(Voice.Waveform, phase);
        float vowel = VowelGain * (first.Next(wave) + second.Next(wave));
        float breath = VoiceMath.GetNoise(ref noise);
        float mixed = (1 - Voice.VowelStrength) * wave + Voice.VowelStrength * vowel;
        return MathF.Tanh(mixed + noiseAmount * breath) * GetLoudness(progress) * Level;
    }

    private float GetSeconds(char character, bool isSound)
    {
        if (isSound)
        {
            return Voice.SoundSeconds;
        }

        if (char.IsWhiteSpace(character))
        {
            return Voice.WordGapSeconds;
        }

        return SpeechTranslator.IsPhraseMark(character) ? Voice.SentenceGapSeconds : 0;
    }

    private static float GetLoudness(float progress)
    {
        float edge = MathF.Min(progress, 1 - progress) / FadeShare;
        return edge >= 1 ? 1 : edge * edge * (3 - 2 * edge);
    }

    /// <summary>Gets the two pitches that ring in a letter. Those of a consonant are only different from each other.</summary>
    private static (float First, float Second, bool IsConsonant) GetResonances(char letter)
    {
        char lowercase = char.ToLowerInvariant(letter);
        return lowercase switch
        {
            'a' => (800, 1200, false),
            'e' => (500, 1900, false),
            'i' => (300, 2300, false),
            'o' => (500, 900, false),
            'u' => (350, 700, false),
            'y' => (300, 2000, false),
            _ => (250 + lowercase * 37 % 550, 1000 + lowercase * 53 % 1500, true),
        };
    }

    /// <summary>A character of the text.</summary>
    private readonly record struct MurmurStep(char Character, bool IsSound, bool IsQuestion);
}
