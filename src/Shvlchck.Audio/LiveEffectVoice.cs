// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Plays an effect that is made while it plays. The mixer uses the same ones again and again.</summary>
/// <remarks>Such an effect has as many samples as the mixer, so at full volume and in the middle they stay exactly as they are.</remarks>
internal sealed class LiveEffectVoice : IMixedVoice
{
    private readonly float[] readSamples = new float[SoundMixer.LongestPart];
    private LiveEffect? effect;
    private float volume;
    private float pan;
    private MusicFade fade;
    private float loudness;
    private long pairsPlayed;

    public bool IsPlaying => effect is not null;

    /// <summary>Gets whether the effect was told to stop. It still plays for a moment, to fade out.</summary>
    public bool IsStopping { get; private set; }

    /// <summary>Gets whether it plays an effect that goes on until the game stops it, and was not stopped yet.</summary>
    public bool MustGoOn => effect is { GoesOn: true } && !IsStopping;

    public SoundEcho? Echo { get; private set; }

    public SoundWay? Way { get; private set; }

    /// <summary>Gets how much of the effect was played.</summary>
    public double SecondsPlayed => (double)pairsPlayed / SoundMixer.SamplesPerSecond;

    /// <summary>Starts an effect, whatever this place did before.</summary>
    public void Start(LiveEffect newEffect, float newVolume, float newPan, SoundEcho? echo, float groupVolume, SoundWay? way = null)
    {
        effect = newEffect;
        volume = newVolume;
        pan = newPan;
        Echo = echo;
        Way = way;
        IsStopping = false;
        fade = MusicFade.AllIn;
        pairsPlayed = 0;

        // One that goes on begins somewhere in the middle, and would click without a moment to come in.
        loudness = newEffect.GoesOn ? 0f : newVolume * groupVolume;
    }

    /// <summary>Lets the effect fade out.</summary>
    /// <param name="fadeSeconds">How long that takes, or 0 for only as long as it needs not to click.</param>
    public void Stop(float fadeSeconds)
    {
        IsStopping = true;
        fade.GoOut(fadeSeconds);
    }

    /// <summary>Ends the effect at once, which can click.</summary>
    public void Cut()
    {
        effect = null;
    }

    public void AddTo(Span<float> output, ReadOnlySpan<float> groupVolumes)
    {
        if (effect is null)
        {
            return;
        }

        Span<float> samples = readSamples.AsSpan(0, output.Length);
        int count = effect.Read(samples);
        float leftShare = MathF.Min(1f, 1f - pan);
        float rightShare = MathF.Min(1f, 1f + pan);

        for (int index = 0; index < count; index += SoundMixer.ChannelCount)
        {
            fade.MoveOn();
            loudness = Voice.MoveToward(loudness, volume * groupVolumes[index / SoundMixer.ChannelCount] * fade.Share);
            output[index] += samples[index] * loudness * leftShare;
            output[index + 1] += samples[index + 1] * loudness * rightShare;
        }

        pairsPlayed += count / SoundMixer.ChannelCount;

        if (count < output.Length || (IsStopping && loudness == 0f))
        {
            effect = null;
        }
    }
}
