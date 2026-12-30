// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>
/// Makes the samples of one kind of sound. It is made once and used again and again, because the sound thread must not make garbage.
/// </summary>
/// <remarks>
/// It works in blocks of a little more than a millisecond. Everything that changes glides from block to block, so nothing clicks.
/// </remarks>
internal abstract class SoundGenerator : LiveEffect
{
    public const int SamplesPerSecond = SoundMixer.SamplesPerSecond;
    public const int BlockLength = 64;
    public const float BlockSeconds = (float)BlockLength / SamplesPerSecond;

    /// <summary>No sound alone is louder. The mixer has room for others then.</summary>
    public const float LoudestSample = 0.89f;

    /// <summary>Deeper tones are not heard, but would take room from the others.</summary>
    private const float DeepestTone = 25f;

    /// <summary>How long a change of <see cref="Share"/> takes for the most part.</summary>
    private const float ShareSeconds = 0.12f;

    /// <summary>Below this share, a sound also gets softer as a whole, so that it is silent at 0.</summary>
    private const float SoftShare = 0.2f;

    /// <summary>At its end, a sound that plays once always goes down to silence for so many samples.</summary>
    private const int EndSamples = 480;

    private readonly float[] left = new float[BlockLength];
    private readonly float[] right = new float[BlockLength];
    private int nextSample = BlockLength;

    private ToneFilter lowEdgeLeft;
    private ToneFilter lowEdgeRight;
    private ToneFilter highEdgeLeft;
    private ToneFilter highEdgeRight;
    private float share;
    private float wantedShare;
    private float loudness;
    private long samplesMade;
    private long length;

    private protected SoundGenerator()
        : base("")
    {
    }

    /// <summary>Gets or sets how much there is of what the file says: 0 is silence, 1 is as in the file, and more is a gust.</summary>
    /// <remarks>The game changes it while the sound thread reads it. A float is always written as a whole.</remarks>
    public float Share
    {
        get => Volatile.Read(ref wantedShare);
        set => Volatile.Write(ref wantedShare, value);
    }

    /// <summary>Gets how long a sound that plays once takes, in seconds.</summary>
    public float Length => (float)length / SamplesPerSecond;

    internal override bool GoesOn => SoundRules.GoesOn(Settings.Kind);

    /// <summary>What the sound is like. The first value only stands there until a sound begins.</summary>
    protected SoundSettings Settings { get; private set; } = new() { Kind = SoundKind.Rain };

    /// <summary>How strong it is right now, from 0 to 1.</summary>
    protected float Strength { get; private set; }

    /// <summary>How this time differs from the usual, from -1 to 1. Two sounds in a row never have almost the same.</summary>
    protected float Variation { get; private set; }

    /// <summary>How far away it is, in meters.</summary>
    protected float Distance { get; private set; }

    /// <summary>How many seconds were made so far.</summary>
    protected float Time => (float)samplesMade / SamplesPerSecond;

    /// <summary>How loud all of the kind is, so that kinds are about as loud as each other.</summary>
    protected abstract float KindLoudness { get; }

    /// <summary>Makes it ready to be played from its beginning.</summary>
    /// <param name="name">What tests and error messages call it.</param>
    /// <param name="settings">What it is like.</param>
    /// <param name="seed">The same number gives the same samples.</param>
    /// <param name="variation">How it differs from the usual, from -1 to 1.</param>
    /// <param name="newShare">How much there is of it.</param>
    /// <param name="distance">How far away it is, or null for what the settings say.</param>
    public void Begin(
        string name, SoundSettings settings, uint seed, float variation = 0f, float newShare = 1f, float? distance = null)
    {
        Name = name;
        Settings = settings;
        Variation = variation * settings.Variety;
        Distance = distance ?? settings.Distance;
        Share = newShare;
        share = newShare;
        Strength = Math.Clamp(settings.Strength * newShare, 0f, 1f);
        loudness = FindLoudness();
        samplesMade = 0;
        nextSample = BlockLength;
        lowEdgeLeft = default;
        lowEdgeRight = default;
        highEdgeLeft = default;
        highEdgeRight = default;
        float low = MathF.Max(settings.Low ?? DeepestTone, DeepestTone);
        lowEdgeLeft.Set(low, ToneFilter.Even);
        lowEdgeRight.Set(low, ToneFilter.Even);
        float high = settings.High ?? SamplesPerSecond;
        highEdgeLeft.Set(high, ToneFilter.Even);
        highEdgeRight.Set(high, ToneFilter.Even);
        Chance chance = new(seed);
        length = (long)(Prepare(ref chance) * SamplesPerSecond);
        Chance = chance;
    }

    internal override int Read(Span<float> samples)
    {
        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            if (nextSample == BlockLength)
            {
                if (!GoesOn && samplesMade >= length)
                {
                    return index;
                }

                MakeBlock();
            }

            samples[index] = left[nextSample];
            samples[index + 1] = right[nextSample];
            nextSample++;
        }

        return samples.Length;
    }

    /// <summary>The chance of the sound. It is a field because it changes with each number.</summary>
    protected Chance Chance;

    /// <summary>Forgets the last sound and gets ready for the next one.</summary>
    /// <param name="chance">Decides what differs this time.</param>
    /// <returns>How many seconds it takes. For a sound that goes on, this means nothing.</returns>
    protected abstract float Prepare(ref Chance chance);

    /// <summary>Adds the next block to both sides, which are silent.</summary>
    protected abstract void Make(Span<float> left, Span<float> right);

    /// <summary>How far a sound that plays once is, from 0 to 1, for something that takes a number of seconds.</summary>
    protected float FindProgress(float seconds)
    {
        return Math.Clamp(Time / seconds, 0f, 1f);
    }

    /// <summary>Gives a side for one of many small sounds, inside of the width of the sound.</summary>
    protected float FindPan()
    {
        return Chance.Signed() * Settings.Width;
    }

    /// <summary>Gives the factor for a number of half tones.</summary>
    protected static float FromHalfTones(float halfTones)
    {
        return MathF.Pow(2f, halfTones / 12f);
    }

    /// <summary>Above the loudest unchanged sample, bends samples softly, so that none is louder than <see cref="LoudestSample"/>.</summary>
    private static float Limit(float sample)
    {
        const float LoudestUnchanged = 0.6f;
        const float Room = LoudestSample - LoudestUnchanged;
        float size = MathF.Abs(sample);
        return size <= LoudestUnchanged
            ? sample
            : MathF.CopySign(LoudestUnchanged + (Room * MathF.Tanh((size - LoudestUnchanged) / Room)), sample);
    }

    private void MakeBlock()
    {
        share += (Share - share) * MathF.Min(1f, BlockSeconds / ShareSeconds * 3f);
        Strength = Math.Clamp(Settings.Strength * share, 0f, 1f);
        left.AsSpan().Clear();
        right.AsSpan().Clear();
        Make(left, right);
        FinishBlock();
        samplesMade += BlockLength;
        nextSample = 0;
    }

    private void FinishBlock()
    {
        float wanted = FindLoudness();
        float change = (wanted - loudness) / BlockLength;
        bool isDuller = Settings.High is not null;

        for (int index = 0; index < BlockLength; index++)
        {
            loudness += change;
            float leftSample = lowEdgeLeft.TakeHigh(left[index]);
            float rightSample = lowEdgeRight.TakeHigh(right[index]);

            if (isDuller)
            {
                leftSample = highEdgeLeft.TakeLow(leftSample);
                rightSample = highEdgeRight.TakeLow(rightSample);
            }

            float end = GoesOn ? 1f : Math.Clamp((length - samplesMade - index) / (float)EndSamples, 0f, 1f);
            left[index] = Limit(leftSample * loudness) * end;
            right[index] = Limit(rightSample * loudness) * end;
        }

        loudness = wanted;
        lowEdgeLeft.Settle();
        lowEdgeRight.Settle();
        highEdgeLeft.Settle();
        highEdgeRight.Settle();
    }

    private float FindLoudness()
    {
        return Settings.Volume * KindLoudness * MathF.Min(1f, share / SoftShare);
    }
}
