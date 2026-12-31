// 261230_code
// 261230_documentation
using Shvlchck.Audio;

namespace Shvlchck.Videos;

/// <summary>The sound of a video. The mixer plays it as music, and it says how much of it was played.</summary>
/// <param name="name">The name of the video.</param>
/// <param name="samples">Left and right samples in turns.</param>
internal sealed class VideoSound(string name, float[] samples) : LiveMusic(name)
{
    private static readonly float[] Silence = new float[1024];

    private int place;
    private long playedPairs;

    /// <summary>How long it is.</summary>
    public double Seconds => (double)samples.Length / SoundMixer.ChannelCount / SoundMixer.SamplesPerSecond;

    /// <summary>How much of it the speakers took, in seconds. It goes on in silence after the end. Any thread may ask.</summary>
    public double PlayedSeconds => (double)Interlocked.Read(ref playedPairs) / SoundMixer.SamplesPerSecond;

    internal override ReadOnlySpan<float> NextSamples => place < samples.Length ? samples.AsSpan(place) : Silence;

    private protected override void Skip(int samplesPerChannel)
    {
        place = Math.Min(place + (samplesPerChannel * SoundMixer.ChannelCount), samples.Length);
        Interlocked.Add(ref playedPairs, samplesPerChannel);
    }
}
