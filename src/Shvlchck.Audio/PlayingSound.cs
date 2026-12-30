// 261229_code
// 261229_documentation
using System.Numerics;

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

    /// <summary>Moves it in a world with depth. Do this in each step for something that moves. When it is over, this does nothing.</summary>
    /// <param name="position">Where it is now, in units of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a <see cref="SoundPlace"/>.</exception>
    public void MoveTo(Vector3 position)
    {
        SoundPlace.ThrowIfWrong(position, nameof(position));
        mixer?.ChangeWay(this, position, static (way, value) => way.MoveTo(value));
    }

    /// <summary>Moves it in a flat world. Do this in each step for something that moves. When it is over, this does nothing.</summary>
    /// <param name="position">Where it is now, in units of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a <see cref="SoundPlace"/>.</exception>
    public void MoveTo(Vector2 position)
    {
        MoveTo(new Vector3(position, 0f));
    }

    /// <summary>Changes everything about its place, such as the room it is in or a filter. When it is over, this does nothing.</summary>
    /// <param name="place">The new place.</param>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a <see cref="SoundPlace"/>.</exception>
    public void ChangePlace(SoundPlace place)
    {
        mixer?.ChangeWay(this, place, static (way, value) => way.ChangePlace(value));
    }

    /// <summary>Changes how loud it is close by. It glides there. When it is over, this does nothing.</summary>
    /// <param name="volume">From 0 for silent to 1 for as loud as it was made.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the volume is not from 0 to 1.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a <see cref="SoundPlace"/>.</exception>
    public void ChangeVolume(float volume)
    {
        SoundMixer.ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        mixer?.ChangeWay(this, volume, static (way, value) => way.ChangeVolume(value));
    }

    /// <summary>Changes how fast and high it is played, such as for a motor. When it is over, this does nothing.</summary>
    /// <param name="pitch">From <see cref="SoundMixer.LowestPitch"/> to <see cref="SoundMixer.HighestPitch"/>, where 1 is normal.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the pitch is outside its limits.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a <see cref="SoundPlace"/>.</exception>
    public void ChangePitch(float pitch)
    {
        mixer?.ChangePitch(this, pitch);
    }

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
