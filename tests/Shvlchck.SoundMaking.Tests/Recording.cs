// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Writes down what a sound sounds like, and measures it, because tests have no ears.</summary>
internal static class Recording
{
    /// <summary>How long a sound that goes on is written down when a test does not say another time.</summary>
    public const float UsualSeconds = 3f;

    /// <summary>The kinds that every test goes through, each with a ground when it needs one.</summary>
    public static TheoryData<SoundKind> Kinds => [.. Enum.GetValues<SoundKind>()];

    /// <summary>Gives values for a kind with nothing but what it needs.</summary>
    public static SoundValues CreateValues(SoundKind kind)
    {
        return new SoundValues
        {
            Kind = kind,
            Ground = kind switch
            {
                SoundKind.Step => SoundGround.Gravel,

                // Only something solid can ring.
                SoundKind.Hit => SoundGround.Metal,
                _ => null,
            },
        };
    }

    /// <summary>Makes a sound in stereo, left and right in turns. One that plays once is made until its end.</summary>
    public static float[] Make(
        SoundSettings settings, uint seed = 1, float variation = 0f, float seconds = UsualSeconds, float? distance = null)
    {
        SoundGenerator generator = Generators.Create(settings.Kind);
        generator.Begin("test", settings, seed, variation, distance: distance);
        float length = generator.GoesOn ? seconds : generator.Length;
        float[] samples = new float[(int)(length * SoundMixer.SamplesPerSecond) * SoundMixer.ChannelCount];
        generator.Read(samples);
        return samples;
    }

    public static float FindPeak(ReadOnlySpan<float> samples)
    {
        float peak = 0f;

        foreach (float sample in samples)
        {
            peak = MathF.Max(peak, MathF.Abs(sample));
        }

        return peak;
    }

    /// <summary>Gives how loud samples are on average, in decibels below the loudest that there can be.</summary>
    public static float FindDecibels(ReadOnlySpan<float> samples)
    {
        double sum = 0.0;

        foreach (float sample in samples)
        {
            sum += (double)sample * sample;
        }

        return (float)(10.0 * Math.Log10((sum / samples.Length) + 1e-12));
    }

    /// <summary>
    /// Gives how much of the sound is in quick changes from sample to sample. It is larger for a bright sound and smaller for a dull
    /// one, however loud they are.
    /// </summary>
    public static float FindBrightness(ReadOnlySpan<float> samples)
    {
        double changes = 0.0;
        double all = 0.0;

        for (int index = SoundMixer.ChannelCount; index < samples.Length; index++)
        {
            double change = samples[index] - samples[index - SoundMixer.ChannelCount];
            changes += change * change;
            all += (double)samples[index] * samples[index];
        }

        return (float)Math.Sqrt(changes / (all + 1e-12));
    }

    /// <summary>Finds the largest step from one sample to the next on the same side, which one hears as a click when it is large.</summary>
    public static float FindLargestJump(ReadOnlySpan<float> samples)
    {
        float largest = 0f;

        for (int index = SoundMixer.ChannelCount; index < samples.Length; index++)
        {
            largest = MathF.Max(largest, MathF.Abs(samples[index] - samples[index - SoundMixer.ChannelCount]));
        }

        return largest;
    }

    /// <summary>Says how alike two pieces of sound are, from 0 for not at all to 1 for the same.</summary>
    public static float Compare(ReadOnlySpan<float> one, ReadOnlySpan<float> other)
    {
        double together = 0.0;
        double first = 0.0;
        double second = 0.0;

        for (int index = 0; index < Math.Min(one.Length, other.Length); index++)
        {
            together += (double)one[index] * other[index];
            first += (double)one[index] * one[index];
            second += (double)other[index] * other[index];
        }

        return (float)Math.Abs(together / (Math.Sqrt(first * second) + 1e-12));
    }
}
