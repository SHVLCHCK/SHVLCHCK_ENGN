// 261227_code
// 261227_documentation
using Shvlchck.Audio;

namespace Shvlchck.Music.Tests;

/// <summary>Lets time go by for a mixer without speakers.</summary>
internal static class MixerTime
{
    private const int LongestPart = 4096;

    /// <summary>Lets the music go on as if it was heard.</summary>
    /// <param name="mixer">The mixer that plays it.</param>
    /// <param name="samplesPerChannel">For how long, in samples of each side.</param>
    public static void SkipLiveMusic(this SoundMixer mixer, int samplesPerChannel)
    {
        Span<float> unheard = stackalloc float[LongestPart];
        int left = samplesPerChannel * SoundMixer.ChannelCount;

        while (left > 0)
        {
            Span<float> part = unheard[..Math.Min(left, LongestPart)];
            mixer.Mix(part);
            left -= part.Length;
        }
    }
}
