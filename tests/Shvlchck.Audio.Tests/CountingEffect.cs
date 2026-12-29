// 261229_code
// 261229_documentation
namespace Shvlchck.Audio.Tests;

/// <summary>An effect that is made while it plays, with the same sample again and again.</summary>
/// <param name="left">The sample of the left side.</param>
/// <param name="right">The sample of the right side.</param>
/// <param name="pairs">How many samples each side has, or null to go on until it is stopped.</param>
internal sealed class CountingEffect(float left, float right, int? pairs = null) : LiveEffect("tester.json")
{
    private int pairsRead;

    internal override bool GoesOn => pairs is null;

    internal override int Read(Span<float> samples)
    {
        int count = Math.Min(samples.Length, ((pairs ?? int.MaxValue / 4) - pairsRead) * SoundMixer.ChannelCount);

        for (int index = 0; index < count; index += SoundMixer.ChannelCount)
        {
            samples[index] = left;
            samples[index + 1] = right;
        }

        pairsRead += count / SoundMixer.ChannelCount;
        return count;
    }
}
