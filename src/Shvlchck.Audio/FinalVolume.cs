// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Changes the volume of the finished sound. It glides to a new volume, because a jump would click.</summary>
internal struct FinalVolume()
{
    /// <summary>From silent to full takes a hundredth of a second.</summary>
    private const float ChangePerSample = 100f / SoundMixer.SamplesPerSecond;

    private float volume = 1f;

    /// <summary>At full volume, not a single sample is changed.</summary>
    /// <param name="samples">The finished sound, left and right in turn.</param>
    /// <param name="goal">The volume to end at.</param>
    public void Apply(Span<float> samples, float goal)
    {
        if (volume == 1f && goal == 1f)
        {
            return;
        }

        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            volume = MoveTowards(volume, goal);
            samples[index] *= volume;
            samples[index + 1] *= volume;
        }
    }

    private static float MoveTowards(float current, float goal)
    {
        return MathF.Abs(goal - current) <= ChangePerSample ? goal : current + (MathF.Sign(goal - current) * ChangePerSample);
    }
}
