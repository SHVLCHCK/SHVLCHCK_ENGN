// 261226_code
// 261226_documentation
namespace Shvlchck.Audio;

/// <summary>
/// How much of a piece of music is heard while it fades in or out. Two pieces that fade into each other are together about as loud as
/// each one alone, because the squares of their two shares always add up to 1.
/// </summary>
internal struct MusicFade
{
    /// <summary>How far it is, from 0 for silent to 1 for all of it. It moves by the same amount with each sample.</summary>
    private float progress;
    private float wantedProgress;
    private float changePerSample;

    /// <summary>Gets a fade that is over, so all of the music is heard.</summary>
    public static MusicFade AllIn => new() { progress = 1f, wantedProgress = 1f, Share = 1f };

    /// <summary>Gets a fade that has not begun, so nothing is heard.</summary>
    public static MusicFade Silent => default;

    /// <summary>Gets what the samples of the music are multiplied with, from 0 to 1.</summary>
    public float Share { get; private set; }

    /// <summary>Lets the music come in from where the fade is now.</summary>
    /// <param name="seconds">How long all of the way from silence takes, or 0 to be there at once.</param>
    public void GoIn(float seconds)
    {
        GoTo(1f, seconds);
    }

    /// <summary>Lets the music go out from where the fade is now.</summary>
    /// <param name="seconds">How long all of the way to silence takes, or 0 to be there at once.</param>
    public void GoOut(float seconds)
    {
        GoTo(0f, seconds);
    }

    public void MoveOn()
    {
        if (progress != wantedProgress)
        {
            progress += Math.Clamp(wantedProgress - progress, -changePerSample, changePerSample);
            UpdateShare();
        }
    }

    private void GoTo(float newProgress, float seconds)
    {
        wantedProgress = newProgress;

        if (seconds > 0f)
        {
            changePerSample = 1f / (seconds * SoundMixer.SamplesPerSecond);
        }
        else
        {
            progress = newProgress;
            UpdateShare();
        }
    }

    private void UpdateShare()
    {
        // At the end it must be exactly 1, because music at full volume is not changed at all.
        Share = progress == 1f ? 1f : MathF.Sin(progress * MathF.PI / 2f);
    }
}
