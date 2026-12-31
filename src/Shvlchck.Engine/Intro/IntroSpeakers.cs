// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Platform;
using Shvlchck.Videos;

namespace Shvlchck.Engine.Intro;

/// <summary>Plays the sound of the intro. It has a mixer and speakers of its own, so nothing of it is left when the game starts.</summary>
internal sealed class IntroSpeakers : IIntroSound, IDisposable
{
    /// <summary>Long enough for the speakers to play the soft end of a sound that is stopped, which would otherwise click.</summary>
    private static readonly TimeSpan TimeToFallSilent = TimeSpan.FromMilliseconds(50);

    private readonly VideoStream video;
    private readonly SoundDevice? device;
    private VideoSound? sound;

    /// <param name="video">The video.</param>
    /// <param name="settings">How loud the player wants it.</param>
    public IntroSpeakers(VideoStream video, IntroSettings settings)
    {
        this.video = video;
        Mixer = new SoundMixer { MainVolume = settings.MainLoudness, MusicVolume = settings.MusicLoudness };

        // The game opens the speakers again and says then that there are none.
        device = Speakers.TryOpen(Mixer, TextWriter.Null);
    }

    public SoundMixer Mixer { get; }

    public double? PlayedSeconds => device is null ? null : sound?.PlayedSeconds;

    public void Play()
    {
        if (sound is null && video.Sound is VideoSound decodedSound)
        {
            sound = decodedSound;
            Mixer.PlayMusic(decodedSound);
        }

        device?.Play();
    }

    public void Pause()
    {
        device?.Pause();
    }

    public void Dispose()
    {
        if (device is not null && sound is not null)
        {
            Mixer.StopMusic();
            Thread.Sleep(TimeToFallSilent);
        }

        device?.Dispose();
    }
}
