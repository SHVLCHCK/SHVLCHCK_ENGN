// 261227_code
// 261227_documentation
using Shvlchck.Audio;

namespace Shvlchck.Engine;

/// <summary>
/// Takes the place of the speakers when there are none, or when a game runs without a window. It mixes all sound and throws it away,
/// so that every sound takes exactly as long as with speakers.
/// </summary>
/// <param name="mixer">The game's mixer.</param>
/// <param name="stepsPerSecond">How many steps the game runs in one second.</param>
internal sealed class SilentSpeakers(SoundMixer mixer, int stepsPerSecond)
{
    private readonly float[] unheardSamples = new float[SoundMixer.LongestPart];
    private long stepCount;
    private long playedSamples;

    /// <summary>
    /// Lets all sound go on for the time of one step. Call it before each step, so that a step sees the music where it is then.
    /// </summary>
    public void PlayStep()
    {
        stepCount++;

        // Counted from the start, because one step can take a number of samples that is not whole.
        long dueSamples = stepCount * SoundMixer.SamplesPerSecond / stepsPerSecond;
        Play((int)(dueSamples - playedSamples) * SoundMixer.ChannelCount);
        playedSamples = dueSamples;
    }

    private void Play(int sampleCount)
    {
        while (sampleCount > 0)
        {
            Span<float> part = unheardSamples.AsSpan(0, Math.Min(sampleCount, unheardSamples.Length));
            mixer.Mix(part);
            sampleCount -= part.Length;
        }
    }
}
