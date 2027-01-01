// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Audio;

/// <summary>A sound in memory. Play it with a <see cref="SoundMixer"/>, as often as you like and also several times at once.</summary>
public sealed class Sound
{
    private const int FewestSamplesPerSecond = 1000;
    private const int MostSamplesPerSecond = 192_000;

    private readonly float[] samples;

    /// <param name="name">The name of its file.</param>
    /// <param name="samples">The samples from -1 to 1. A sound with two channels has left and right in turns.</param>
    /// <param name="channelCount">1 or 2.</param>
    /// <param name="samplesPerSecond">How many samples each channel has for one second.</param>
    /// <param name="loop">The part that repeats. Without one, the whole sound does.</param>
    internal Sound(string name, float[] samples, int channelCount, int samplesPerSecond, LoopRange? loop = null)
    {
        Name = name;
        this.samples = samples;
        ChannelCount = channelCount;
        SamplesPerSecond = samplesPerSecond;
        Loop = loop ?? new LoopRange(Start: 0, End: Length);
    }

    /// <summary>Gets how long the sound is at its normal pitch, in seconds.</summary>
    public float Seconds => (float)Length / SamplesPerSecond;

    /// <summary>The name of the file, such as "sounds/hit.wav".</summary>
    internal string Name { get; }

    internal int ChannelCount { get; }

    internal int SamplesPerSecond { get; }

    /// <summary>How many samples each channel has.</summary>
    internal int Length => samples.Length / ChannelCount;

    /// <summary>The part that music and loops repeat after they have played everything before it.</summary>
    internal LoopRange Loop { get; }

    /// <summary>Reads a WAV file from the game's data.</summary>
    /// <remarks>
    /// The file can have one or two channels. The samples can be whole numbers of 8, 16, 24 or 32 bits, or floating-point
    /// numbers of 32 bits. Compressed WAV files do not work.<br/>
    /// A file can have loop points, which music programs write. Music and loops then play what comes before them only once.
    /// </remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the WAV file, such as "sounds/hit.wav".</param>
    /// <returns>The sound.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, is damaged, is not a WAV file or is of a kind that is not supported.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when the data or the name is missing.</exception>
    /// <exception cref="IOException">Thrown when the file is there and cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when the game is not allowed to read the file.</exception>
    public static Sound Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() => FromWav(data.ReadBytes(fileName), fileName));
    }

    /// <summary>Makes a sound from samples that the game worked out itself.</summary>
    /// <remarks>Do this while the game loads. The samples are copied.</remarks>
    /// <param name="name">What tests and error messages call it, such as "wind".</param>
    /// <param name="samples">
    /// The samples, at least one for each channel. A file goes from -1 to 1. Values outside that are kept as they are. With two channels,
    /// left and right come in turns.
    /// </param>
    /// <param name="samplesPerSecond">How many samples each channel has for one second, from 1000 to 192000.</param>
    /// <param name="channelCount">1 for the same on both sides, or 2 for left and right.</param>
    /// <returns>The sound.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the name is empty, there are no samples or a side has too few, or one of them is not a finite number.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when there are more than two channels or none, or the number of samples for one second is outside its limits.
    /// </exception>
    public static Sound FromSamples(string name, ReadOnlySpan<float> samples, int samplesPerSecond, int channelCount = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        SoundMixer.ThrowIfOutside(samplesPerSecond, FewestSamplesPerSecond, MostSamplesPerSecond, nameof(samplesPerSecond));
        SoundMixer.ThrowIfOutside(channelCount, 1, SoundMixer.ChannelCount, nameof(channelCount));

        if (samples.IsEmpty || samples.Length % channelCount != 0)
        {
            throw new ArgumentException(
                $"There are {samples.Length} samples for {channelCount} channels. Give at least one for each channel, and equally many.",
                nameof(samples));
        }

        foreach (float sample in samples)
        {
            if (!float.IsFinite(sample))
            {
                throw new ArgumentException($"One of the samples is {sample}, which is not a finite number.", nameof(samples));
            }
        }

        return new Sound(name, samples.ToArray(), channelCount, samplesPerSecond);
    }

    /// <summary>Reads the contents of a WAV file. The name tells sounds and error messages apart.</summary>
    internal static Sound FromWav(ReadOnlySpan<byte> wav, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return WavReader.Read(wav, name);
    }

    /// <summary>Gives one sample. A sound with one channel gives the same one for left and right.</summary>
    /// <param name="index">The place in the sound, from 0 up to but not including <see cref="Length"/>.</param>
    /// <param name="side">0 for left and 1 for right.</param>
    internal float GetSample(int index, int side)
    {
        return ChannelCount == 1 ? samples[index] : samples[(index * 2) + side];
    }
}
