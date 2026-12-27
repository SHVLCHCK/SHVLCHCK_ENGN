// 261227_code
// 261227_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Audio.Tests;

/// <summary>
/// Listens for false tones. The mixer reads between the samples of a sound when it plays it at another pitch, and what it finds there
/// is not exactly right. That adds tones that nobody made.
/// </summary>
public sealed class PitchedLoopTests
{
    private const int LoopLength = 48_000;

    /// <summary>
    /// The mixer plays this many samples of each pitch. With a loop of 48,000 samples and pitches of whole parts of it, every true
    /// tone then fits into it exactly, and everything else is false.
    /// </summary>
    private const int OutputLength = 1 << 18;

    /// <summary>
    /// A sound without high tones, such as an engine, stays clean at every pitch. A bright one does not, which is why loops that
    /// change their pitch should have low tones.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(13)]
    [InlineData(17)]
    public void ALoopOfLowTonesHasNoFalseTonesAtAnyPitch(int loops)
    {
        Assert.InRange(GetFalseShare(loops, 70, 140, 210, 420, 980), 0.0, 0.000001);

        // From 24,000 vibrations per second on, a tone even comes back as a false one with all of its strength.
        Assert.InRange(GetFalseShare(loops, 7000, 11000), 0.00001, 0.5);
    }

    /// <summary>Plays a loop, and compares the energy of its false tones with all of it.</summary>
    /// <param name="loops">How many times the loop fits into the output, which decides the pitch.</param>
    /// <param name="tones">The tones of the loop, in vibrations per loop.</param>
    private static double GetFalseShare(int loops, params int[] tones)
    {
        float pitch = (float)((double)loops * LoopLength / OutputLength);
        SoundMixer mixer = new();
        mixer.PlayLoop(CreateLoop(tones), volume: 0.5f, pitch: pitch);

        // The loop needs a moment to rise from silence.
        mixer.Mix(new float[LoopLength]);
        float[] output = new float[OutputLength * SoundMixer.ChannelCount];
        mixer.Mix(output);

        double[] left = [.. Enumerable.Range(0, OutputLength).Select(index => (double)output[index * SoundMixer.ChannelCount])];
        double[] energies = Spectrum.GetEnergies(left);
        HashSet<int> trueTones = [.. tones.Select(tone => tone * loops)];
        double wrong = energies.Index().Where(tone => !trueTones.Contains(tone.Index)).Sum(tone => tone.Item);
        return wrong / energies.Sum();
    }

    private static Sound CreateLoop(int[] tones)
    {
        short[] samples = new short[LoopLength];

        for (int index = 0; index < LoopLength; index++)
        {
            double value = tones.Sum(tone => Math.Sin(Math.Tau * tone * index / LoopLength)) / tones.Length;
            samples[index] = (short)Math.Round(value * 30_000.0);
        }

        byte[] data = [.. samples.SelectMany(BitConverter.GetBytes)];
        return WavReader.Read(WavFileBuilder.Create(data, samplesPerSecond: SoundMixer.SamplesPerSecond), "loop.wav");
    }
}
