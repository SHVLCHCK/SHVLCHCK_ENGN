// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>
/// An effect or a voice that was started, to ask how far it is or to stop it. The methods <c>PlayEffect</c> and
/// <see cref="SoundMixer.PlayVoice"/> of the mixer return it.
/// </summary>
/// <remarks>
/// Most games do not need to keep it, except for an effect that goes on until it is stopped. After the end of the sound, <see cref="Stop"/> does nothing. The default value is a sound that
/// is over.
/// </remarks>
public readonly struct PlayingSound
{
    private readonly SoundMixer? mixer;

    internal PlayingSound(SoundMixer mixer, SoundGroup group, int place, long number)
    {
        this.mixer = mixer;
        Group = group;
        Place = place;
        Number = number;
    }

    /// <summary>Gets whether it still plays, also while it fades out or is silent because its volume is 0.</summary>
    public bool IsPlaying => SecondsPlayed is not null;

    /// <summary>
    /// Gets how much of the sound was played, in seconds, or null when it is over. It counts at the sound's normal pitch and follows
    /// the speakers. Without a window, it goes on by the length of each step.
    /// </summary>
    public float? SecondsPlayed => mixer?.FindSecondsPlayed(this);

    /// <summary>Gets whether it was told to stop and still fades out.</summary>
    internal bool IsStopping => mixer?.IsFadingOut(this) ?? false;

    internal SoundGroup Group { get; }

    /// <summary>Which place of its group in the mixer it uses.</summary>
    internal int Place { get; }

    /// <summary>The number that the mixer gave it. Another sound in the same place has another one.</summary>
    internal long Number { get; }

    /// <summary>Lets it fade out. When it is over or was stopped before, this does nothing.</summary>
    /// <param name="fadeSeconds">
    /// How long that takes, up to <see cref="SoundMixer.LongestMusicFade"/>. 0 is a hundredth of a second, so that nothing clicks.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the time is outside its limits.
    /// </exception>
    public void Stop(float fadeSeconds = 0f)
    {
        SoundMixer.ThrowIfOutside(fadeSeconds, 0f, SoundMixer.LongestMusicFade, nameof(fadeSeconds));
        mixer?.Stop(this, fadeSeconds);
    }
}
