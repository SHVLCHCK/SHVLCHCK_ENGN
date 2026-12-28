// 261227_code
// 261227_documentation
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>Says a line in real words: vocal folds that buzz, and a throat that shapes the buzz into sounds.</summary>
/// <remarks>It gives the same samples as the formant speech of the voice editor.</remarks>
internal sealed class WordsRenderer : LineRenderer
{
    /// <summary>The filters are tuned only every few samples, because that takes the most time.</summary>
    private const int TuneInterval = 8;

    /// <summary>In the last part of a sound, the mouth gets ready for the next one: from here on, and up to this share.</summary>
    private const float LeanStart = 0.55f;
    private const float LeanShare = 0.35f;

    /// <summary>A weak vowel is pulled this far to "uh".</summary>
    private const float WeakVowelPull = 0.45f;
    private const float NeutralFirst = 500;
    private const float NeutralSecond = 1500;
    private const float NeutralThird = 2500;

    private const float WeakVowelLoudness = 0.75f;
    private const float StrongVowelLoudness = 1.1f;

    private const float BreathShare = 0.5f;

    /// <summary>How much of the breath is heard while the vocal folds are shut.</summary>
    private const float BreathWhileShut = 0.4f;

    private const float ShortestGlide = 0.001f;

    private readonly ReusableList<SpeechStep> steps = new(UsualParts);

    private VocalFolds folds;
    private Throat throat;
    private MouthPosition mouth;

    private SoundTarget target;
    private SoundTarget next;
    private bool isLeaning;
    private float glideShare;
    private float progressPerSample;
    private int silentLength;

    protected override float FadeSeconds => 0.01f;

    protected override void AddParts(ReadOnlySpan<char> text, Pronunciations pronunciations)
    {
        folds = new VocalFolds(Voice, SamplesPerSecond);
        throat = new Throat(Voice.ThroatScale, SamplesPerSecond);
        mouth = new MouthPosition();
        SpeechTranslator.Translate(text, pronunciations, steps);

        for (int index = 0; index < steps.Count; index++)
        {
            SpeechStep step = steps[index];
            float openness = step.Kind == StepKind.Sound ? MouthShapes.GetOpenness(step.Sound, step.Stress) : 0;
            AddPart(step.TextStart, SpeechRhythm.GetSeconds(steps.Items, index, Voice), openness);
        }
    }

    protected override void StartPart(int index, int length)
    {
        SpeechStep step = steps[index];
        bool isSound = step.Kind == StepKind.Sound;
        target = isSound ? CreateTarget(step) : mouth.CreatePauseTarget();
        isLeaning = isSound && index + 1 < steps.Count && steps[index + 1].Kind == StepKind.Sound;
        next = isLeaning ? SoundTarget.Get(steps[index + 1].Sound) : target;
        glideShare = 1 - MathF.Exp(-1 / (MathF.Max(target.GlideSeconds, ShortestGlide) * SamplesPerSecond));
        silentLength = (int)(target.SilentShare * length);
        progressPerSample = 1f / length;

        if (isSound)
        {
            folds.PitchTarget = SpeechRhythm.GetPitch(step, Voice);
        }
    }

    protected override void RenderPart(int index, int partOffset, int lineOffset, Span<short> samples)
    {
        for (int sample = 0; sample < samples.Length; sample++)
        {
            int offset = partOffset + sample;
            mouth.MoveTo(target, next, GetLean(offset), isSilent: offset < silentLength, glideShare);

            if ((lineOffset + sample) % TuneInterval == 0)
            {
                throat.Tune(mouth);
            }

            samples[sample] = VoiceMath.ToSample(GetNext());
        }
    }

    private float GetNext()
    {
        folds.Advance(Voice.Jitter, SamplesPerSecond);
        float breath = folds.GetNoise() * (Voice.Breath * BreathShare) * (BreathWhileShut + (1 - BreathWhileShut) * folds.Airflow);
        float source = (folds.Buzz * mouth.Voicing + breath) * mouth.Loudness;
        float vowel = throat.GetVowel(source);
        float hiss = throat.GetHiss(folds.GetNoise(), mouth.Hiss);
        return MathF.Tanh(vowel + hiss) * Level;
    }

    private float GetLean(int offset)
    {
        return isLeaning
            ? LeanShare * Math.Clamp((offset * progressPerSample - LeanStart) / (1 - LeanStart), 0, 1)
            : 0;
    }

    private SoundTarget CreateTarget(in SpeechStep step)
    {
        SoundTarget sound = SoundTarget.Get(step.Sound);

        // Half the setting is a quarter of the noise, because that is how ears work.
        sound = sound with { Hiss = sound.Hiss * Voice.ConsonantHiss * Voice.ConsonantHiss };

        if (!step.Sound.IsVowel())
        {
            return sound;
        }

        return step.Stress switch
        {
            Stress.Strong => sound with { Loudness = sound.Loudness * StrongVowelLoudness },
            Stress.Weak => sound with
            {
                First = VoiceMath.Mix(sound.First, NeutralFirst, WeakVowelPull),
                Second = VoiceMath.Mix(sound.Second, NeutralSecond, WeakVowelPull),
                Third = VoiceMath.Mix(sound.Third, NeutralThird, WeakVowelPull),
                Loudness = sound.Loudness * WeakVowelLoudness,
            },
            _ => sound,
        };
    }
}
