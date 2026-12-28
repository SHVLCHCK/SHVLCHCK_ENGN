// 261227_code
// 261227_documentation
namespace Shvlchck.Audio.Tests;

/// <summary>A sound that is made while it plays, with samples that a test chooses.</summary>
internal sealed class CountingSound(float[] samples, int samplesPerSecond = SoundMixer.SamplesPerSecond) : LiveSound("Tester")
{
    private int place;

    internal override int SamplesPerSecond => samplesPerSecond;

    internal override int Read(Span<float> output)
    {
        int count = Math.Min(output.Length, samples.Length - place);
        samples.AsSpan(place, count).CopyTo(output);
        place += count;
        return count;
    }
}
