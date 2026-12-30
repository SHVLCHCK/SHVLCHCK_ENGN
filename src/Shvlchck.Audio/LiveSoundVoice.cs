// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Plays a sound that is made while it plays. The mixer uses the same ones again and again.</summary>
/// <remarks>
/// Such a sound has fewer samples than the speakers need. A curve through four of them finds the ones between, because a straight
/// line between two would add a faint hiss to a spoken voice. A sound with as many samples as the speakers need is not changed.
/// </remarks>
internal sealed class LiveSoundVoice : IMixedVoice
{
    private const int SamplesReadAtOnce = 128;

    private readonly float[] readSamples = new float[SamplesReadAtOnce];
    private LiveSound? sound;
    private float volume;
    private float pan;
    private MusicFade fade;
    private bool isStopping;
    private float loudness;

    /// <summary>The next place in <see cref="readSamples"/>, and how many of them are filled.</summary>
    private int nextSample;
    private int readCount;

    /// <summary>How many samples the sound gave so far. When it is over, this is its length.</summary>
    private long soundLength;
    private bool isAllRead;

    /// <summary>Four samples in a row. What is heard is between the second and the third.</summary>
    private float before;
    private float current;
    private float after;
    private float afterNext;

    /// <summary>
    /// The place in the sound: whole samples, and the way from there to the next one. The way is counted in parts that are as many as
    /// the speakers need samples in one second, so that it is always exact and a sound never takes a sample more or less.
    /// </summary>
    private long position;
    private int partsToNext;

    public bool IsPlaying => sound is not null;

    /// <summary>Gets whether the sound was told to stop. It still plays for a moment, to fade out.</summary>
    public bool IsStopping => isStopping;

    /// <summary>Gets null, because voices have no place.</summary>
    public SoundWay? Way => null;

    public SoundEcho? Echo { get; private set; }

    /// <summary>Gets what happens to the music while this is heard, or null.</summary>
    public MusicDip? MusicDip { get; private set; }

    /// <summary>Gets how much of the sound was played.</summary>
    public double SecondsPlayed => sound is null ? 0d : (position + ((double)partsToNext / SoundMixer.SamplesPerSecond)) / sound.SamplesPerSecond;

    /// <summary>Starts a sound, whatever this place did before.</summary>
    public void Start(LiveSound newSound, float newVolume, float newPan, SoundEcho? echo, MusicDip? musicDip, float groupVolume)
    {
        sound = newSound;
        volume = newVolume;
        pan = newPan;
        Echo = echo;
        MusicDip = musicDip;
        isStopping = false;
        fade = MusicFade.AllIn;
        loudness = newVolume * groupVolume;
        nextSample = 0;
        readCount = 0;
        soundLength = 0;
        isAllRead = false;
        position = 0;
        partsToNext = 0;
        before = 0f;
        current = ReadNext(newSound);
        after = ReadNext(newSound);
        afterNext = ReadNext(newSound);
    }

    /// <summary>Lets the sound fade out.</summary>
    /// <param name="fadeSeconds">How long that takes, or 0 for only as long as it needs not to click.</param>
    public void Stop(float fadeSeconds)
    {
        isStopping = true;
        fade.GoOut(fadeSeconds);
    }

    /// <summary>Ends the sound at once, which can click.</summary>
    public void Cut()
    {
        sound = null;
    }

    public void AddTo(Span<float> output, ReadOnlySpan<float> groupVolumes)
    {
        float leftShare = MathF.Min(1f, 1f - pan);
        float rightShare = MathF.Min(1f, 1f + pan);

        for (int index = 0; index < output.Length && sound is not null; index += SoundMixer.ChannelCount)
        {
            if (isAllRead && position >= soundLength)
            {
                sound = null;
                return;
            }

            fade.MoveOn();
            loudness = Voice.MoveToward(loudness, volume * groupVolumes[index / SoundMixer.ChannelCount] * fade.Share);
            float sample = FindSample() * loudness;
            output[index] += sample * leftShare;
            output[index + 1] += sample * rightShare;
            MoveOn(sound);

            if (isStopping && loudness == 0f)
            {
                sound = null;
            }
        }
    }

    /// <summary>A cubic Hermite curve, which goes exactly through the samples.</summary>
    private float FindSample()
    {
        float way = (float)partsToNext / SoundMixer.SamplesPerSecond;
        float slope = (after - before) * 0.5f;
        float nextSlope = (afterNext - current) * 0.5f;
        float difference = after - current;
        float square = (3f * difference) - (2f * slope) - nextSlope;
        float cube = slope + nextSlope - (2f * difference);
        return (((((cube * way) + square) * way) + slope) * way) + current;
    }

    private void MoveOn(LiveSound playedSound)
    {
        partsToNext += playedSound.SamplesPerSecond;

        while (partsToNext >= SoundMixer.SamplesPerSecond)
        {
            partsToNext -= SoundMixer.SamplesPerSecond;
            position++;
            before = current;
            current = after;
            after = afterNext;
            afterNext = ReadNext(playedSound);
        }
    }

    /// <summary>Gives the next sample of the sound, and silence after its end.</summary>
    private float ReadNext(LiveSound playedSound)
    {
        if (nextSample == readCount && !isAllRead)
        {
            readCount = playedSound.Read(readSamples);
            nextSample = 0;
            soundLength += readCount;
            isAllRead = readCount < readSamples.Length;
        }

        return nextSample < readCount ? readSamples[nextSample++] : 0f;
    }
}
