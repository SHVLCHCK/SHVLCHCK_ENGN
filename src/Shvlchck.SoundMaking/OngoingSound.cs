// 261229_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>A sound that goes on until it is stopped, such as rain. <see cref="SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)"/> begins it.</summary>
/// <remarks>
/// When it is over, changing it does nothing, although a value that is not allowed is still refused. While it fades out, it can still be
/// changed. Start a new one to hear it again.
/// </remarks>
public sealed class OngoingSound
{
    /// <summary>The most of a sound there can be, compared to what its file says.</summary>
    public const float MostShare = 2f;

    private readonly SoundGenerator generator;
    private readonly PlayingSound sound;
    private float share;

    internal OngoingSound(SoundGenerator generator, PlayingSound sound, float share)
    {
        this.generator = generator;
        this.sound = sound;
        this.share = share;
    }

    /// <summary>Gets whether it was not stopped yet, or still fades out. It also goes on while it is silent.</summary>
    public bool IsPlaying => sound.IsPlaying;

    /// <summary>
    /// Gets or sets how much of it there is: 0 is silence, 1 is what the file says, and up to <see cref="MostShare"/> is more, such as in a
    /// gust of wind. Less rain is not only softer, but has fewer drops. Set it in every step if you like. It glides there, so nothing clicks.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not from 0 to <see cref="MostShare"/>.
    /// </exception>
    public float Share
    {
        get => share;
        set
        {
            SoundMixer.ThrowIfOutside(value, 0f, MostShare, nameof(Share));
            share = value;

            // When it is over, another sound may use the same generator.
            if (sound.IsPlaying)
            {
                generator.Share = value;
            }
        }
    }

    /// <summary>Moves it in a world with depth. Do this in each step for something that moves. When it is over, this does nothing.</summary>
    /// <param name="position">Where it is now, in units of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was started without a <see cref="SoundPlace"/>.</exception>
    public void MoveTo(Vector3 position)
    {
        sound.MoveTo(position);
    }

    /// <summary>Moves it in a flat world. Do this in each step for something that moves. When it is over, this does nothing.</summary>
    /// <param name="position">Where it is now, in units of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not a usual one.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was started without a <see cref="SoundPlace"/>.</exception>
    public void MoveTo(Vector2 position)
    {
        sound.MoveTo(position);
    }

    /// <summary>Changes everything about its place, such as the room it is in or a filter. When it is over, this does nothing.</summary>
    /// <param name="place">The new place.</param>
    /// <exception cref="InvalidOperationException">Thrown when it was started without a <see cref="SoundPlace"/>.</exception>
    public void ChangePlace(SoundPlace place)
    {
        sound.ChangePlace(place);
    }

    /// <summary>Changes how fast and high it is played, such as for a motor that speeds up. When it is over, this does nothing.</summary>
    /// <param name="pitch">From <see cref="SoundMixer.LowestPitch"/> to <see cref="SoundMixer.HighestPitch"/>, where 1 is normal.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the pitch is outside its limits.</exception>
    /// <exception cref="InvalidOperationException">Thrown when it was started without a <see cref="SoundPlace"/>.</exception>
    public void ChangePitch(float pitch)
    {
        sound.ChangePitch(pitch);
    }

    /// <summary>Lets it fade out. When it was stopped before, this does nothing.</summary>
    /// <param name="fadeSeconds">
    /// How long that takes, up to <see cref="SoundMixer.LongestMusicFade"/>. 0 is a hundredth of a second, so that nothing clicks.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the time is outside its limits.
    /// </exception>
    public void Stop(float fadeSeconds = 0f)
    {
        sound.Stop(fadeSeconds);
    }
}
