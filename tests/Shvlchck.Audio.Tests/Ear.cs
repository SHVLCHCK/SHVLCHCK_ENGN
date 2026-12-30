// 261229_code
// 261229_documentation
namespace Shvlchck.Audio.Tests;

/// <summary>Listens to a mixer, and measures what it hears.</summary>
internal sealed class Ear(SoundMixer mixer)
{
    public const int Rate = SoundMixer.SamplesPerSecond;

    /// <summary>A game step, after which things are somewhere else.</summary>
    public const float StepSeconds = 1f / 60f;

    /// <summary>Long enough for every glide.</summary>
    public const float SettleSeconds = 0.5f;

    /// <summary>Makes a sound with the same sample again and again, so that its loudness is easy to read.</summary>
    public static Sound CreateSteady(float sample = 0.5f)
    {
        return new Sound("steady.wav", [.. Enumerable.Repeat(sample, Rate)], channelCount: 1, Rate);
    }

    /// <summary>Makes a second of a tone. Whole numbers repeat without a gap.</summary>
    public static Sound CreateTone(int hertz, float loudness = 0.5f)
    {
        return new Sound(
            "tone.wav", [.. Enumerable.Range(0, Rate).Select(index => loudness * MathF.Sin(MathF.Tau * hertz * index / Rate))], channelCount: 1, Rate);
    }

    /// <summary>Listens for a while.</summary>
    /// <returns>Left and right samples in turns.</returns>
    public float[] Listen(float seconds = SettleSeconds)
    {
        float[] output = new float[(int)MathF.Round(seconds * Rate) * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return output;
    }

    /// <summary>Lets a game go on, and listens to each of its steps.</summary>
    /// <param name="seconds">How long.</param>
    /// <param name="step">What the game does in a step, with the time since the beginning.</param>
    public float[] ListenWhile(float seconds, Action<float> step)
    {
        List<float> all = [];

        for (int count = 0; count * StepSeconds < seconds; count++)
        {
            step(count * StepSeconds);
            all.AddRange(Listen(StepSeconds));
        }

        return [.. all];
    }

    /// <summary>Gives the last samples of both sides after everything has come to rest.</summary>
    public (float Left, float Right) FindLoudness()
    {
        float[] heard = Listen();
        return (heard[^2], heard[^1]);
    }

    public static float[] TakeSide(float[] samples, int side)
    {
        return [.. samples.Where((_, index) => index % SoundMixer.ChannelCount == side)];
    }

    /// <summary>Counts how often the left side goes up through zero in a second.</summary>
    public static float FindHertz(float[] samples)
    {
        float[] left = TakeSide(samples, 0);
        List<float> crossings = [];

        for (int index = 1; index < left.Length; index++)
        {
            if (left[index - 1] < 0f && left[index] >= 0f)
            {
                crossings.Add(index - (left[index] / (left[index] - left[index - 1])));
            }
        }

        return (crossings.Count - 1) * Rate / (crossings[^1] - crossings[0]);
    }

    /// <summary>Gives the largest change from one sample to the next. A click is a large one.</summary>
    public static float FindLargestJump(float[] samples)
    {
        return Enumerable.Range(SoundMixer.ChannelCount, samples.Length - SoundMixer.ChannelCount)
            .Max(index => MathF.Abs(samples[index] - samples[index - SoundMixer.ChannelCount]));
    }

    public static float FindPower(ReadOnlySpan<float> samples)
    {
        double sum = 0.0;

        foreach (float sample in samples)
        {
            sum += (double)sample * sample;
        }

        return (float)(sum / samples.Length);
    }

    public static float FindDecibels(ReadOnlySpan<float> samples)
    {
        return 10f * MathF.Log10(FindPower(samples) + 1e-20f);
    }
}
