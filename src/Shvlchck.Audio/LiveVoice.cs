// 261227_code
// 261227_documentation
namespace Shvlchck.Audio;

/// <summary>Plays music that is made while it plays. At full volume its samples are not changed at all.</summary>
internal sealed class LiveVoice
{
    private LiveMusic? music;
    private bool isStopping;
    private GlidingValue volume;
    private MusicFade fade;

    public bool IsPlaying => music is not null;

    /// <summary>Gets whether the music was told to stop. It still plays while it fades out.</summary>
    public bool IsStopping => isStopping;

    /// <summary>Gets what the last sample was multiplied with.</summary>
    public float Loudness { get; private set; }

    /// <summary>Starts music, whatever this voice did before.</summary>
    /// <param name="newMusic">The music.</param>
    /// <param name="newVolume">The volume of this music.</param>
    /// <param name="groupVolume">The volume of all music.</param>
    /// <param name="fadeSeconds">How long it fades in, or 0 to be there at once.</param>
    public void Start(LiveMusic newMusic, float newVolume, float groupVolume, float fadeSeconds)
    {
        music = newMusic;
        volume = new GlidingValue(newVolume);
        isStopping = false;
        fade = MusicFade.Silent;
        fade.GoIn(fadeSeconds);

        // Music that goes on in the middle would click without a short rise from silence. A beginning needs no change.
        Loudness = newMusic.HasStarted ? 0f : newVolume * groupVolume * fade.Share;
    }

    /// <summary>Says whether this voice plays the music and was not told to stop.</summary>
    public bool Plays(LiveMusic otherMusic)
    {
        return music == otherMusic && !isStopping;
    }

    /// <summary>Says whether this voice plays the music, or still fades it out.</summary>
    public bool Holds(LiveMusic otherMusic)
    {
        return music == otherMusic;
    }

    public void ChangeVolume(float newVolume)
    {
        volume.GlideTo(newVolume);
    }

    /// <summary>Lets the music fade out.</summary>
    /// <param name="fadeSeconds">How long that takes, or 0 for only as long as it needs not to click.</param>
    public void Stop(float fadeSeconds)
    {
        isStopping = true;
        fade.GoOut(fadeSeconds);
    }

    /// <summary>Lets music that fades out go on after all.</summary>
    public void Resume(float newVolume, float fadeSeconds)
    {
        isStopping = false;
        volume.GlideTo(newVolume);
        fade.GoIn(fadeSeconds);
    }

    /// <summary>Adds the next part of the music to what is there.</summary>
    /// <param name="output">Left and right samples in turns.</param>
    /// <param name="groupVolumes">The volume of all music, for each pair of samples.</param>
    public void AddTo(Span<float> output, ReadOnlySpan<float> groupVolumes)
    {
        while (output.Length > 0 && music is not null)
        {
            ReadOnlySpan<float> samples = music.NextSamples;
            int length = Math.Min(samples.Length, output.Length);
            AddSamples(samples[..length], output, groupVolumes);
            music.MoveOn(length / SoundMixer.ChannelCount);
            output = output[length..];
            groupVolumes = groupVolumes[(length / SoundMixer.ChannelCount)..];

            if (isStopping && Loudness == 0f)
            {
                music = null;
            }
        }
    }

    private void AddSamples(ReadOnlySpan<float> samples, Span<float> output, ReadOnlySpan<float> groupVolumes)
    {
        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            volume.MoveOn();
            fade.MoveOn();
            Loudness = Voice.MoveToward(Loudness, volume.Current * groupVolumes[index / SoundMixer.ChannelCount] * fade.Share);
            output[index] += samples[index] * Loudness;
            output[index + 1] += samples[index + 1] * Loudness;
        }
    }
}
