// 261230_code
// 261230_documentation
using Shvlchck.Videos;

namespace Shvlchck.Engine.Intro;

/// <summary>Shows a video from its first picture to its end, and decides when to stop earlier.</summary>
/// <remarks>
/// The sound goes on evenly, and the pictures follow it. On a slow computer pictures are left out, but nothing here waits for a decoder or
/// for speakers, so the game after it always starts.
/// </remarks>
/// <param name="pictures">The pictures.</param>
/// <param name="screen">The window.</param>
/// <param name="sound">The speakers.</param>
/// <param name="time">The watch.</param>
internal sealed class IntroPlayback(IPictureSource pictures, IIntroScreen screen, IIntroSound sound, TimeProvider time)
{
    /// <summary>How long the first picture may take.</summary>
    internal const double LongestStart = 2.0;

    /// <summary>How far the pictures may fall behind.</summary>
    internal const double LongestDelay = 2.0;

    /// <summary>How much longer than the video everything may take.</summary>
    internal const double LongestExtraTime = 3.0;

    /// <summary>When the speakers took nothing for so long, they are gone or stuck, and the pictures no longer follow them.</summary>
    private const double LongestSilence = 0.3;

    /// <summary>Where the video is.</summary>
    private readonly PlaybackClock clock = new(time);

    /// <summary>How long it really takes. The time in which the window is minimized does not count.</summary>
    private readonly PlaybackClock watch = new(time);

    private double lastPlayedSeconds;
    private double lastPlayedAt;

    /// <summary>When the picture on the screen should have come, in the time of the video.</summary>
    private double shownSeconds;

    /// <summary>Shows the video. When this returns, it is over.</summary>
    public IntroEnd Run()
    {
        return WaitForFirstPicture() ?? ShowPictures();
    }

    /// <summary>Shows black until the first picture is ready. What the player presses until then was not meant for the intro.</summary>
    /// <returns>Why the intro ends already, or null when it can begin.</returns>
    private IntroEnd? WaitForFirstPicture()
    {
        long start = time.GetTimestamp();

        do
        {
            screen.ReadInput();

            if (screen.IsCloseRequested)
            {
                return IntroEnd.WindowClosed;
            }

            if (time.GetElapsedTime(start).TotalSeconds > LongestStart)
            {
                return IntroEnd.NoPicture;
            }

            ShowAgainOrRest();
        }
        while (pictures.Peek() is null);

        return null;
    }

    private IntroEnd ShowPictures()
    {
        while (true)
        {
            bool wasSomethingPressed = screen.ReadInput();

            if (screen.IsCloseRequested)
            {
                return IntroEnd.WindowClosed;
            }

            if (wasSomethingPressed)
            {
                return IntroEnd.Skipped;
            }

            if (screen.IsMinimized)
            {
                Pause();
                continue;
            }

            MoveOn();

            if (pictures.IsFinished && clock.Seconds >= pictures.Seconds)
            {
                return IntroEnd.Finished;
            }

            if (!pictures.IsFinished && clock.Seconds - shownSeconds > LongestDelay)
            {
                return IntroEnd.TooSlow;
            }

            if (watch.Seconds > pictures.Seconds + LongestExtraTime)
            {
                return IntroEnd.TooLong;
            }
        }
    }

    private void Pause()
    {
        clock.Pause();
        watch.Pause();
        sound.Pause();
        screen.Rest();
    }

    private void MoveOn()
    {
        clock.Run();
        watch.Run();
        sound.Play();
        FollowSound();

        if (TakeDuePicture() is VideoPicture picture)
        {
            screen.Show(picture);
            shownSeconds = picture.Seconds;
            pictures.Return(picture);
        }
        else
        {
            screen.ShowAgain();
        }
    }

    /// <summary>Lets the pictures follow the speakers, unless there are none or they are stuck.</summary>
    private void FollowSound()
    {
        if (sound.PlayedSeconds is not double playedSeconds)
        {
            return;
        }

        if (playedSeconds != lastPlayedSeconds)
        {
            lastPlayedSeconds = playedSeconds;
            lastPlayedAt = watch.Seconds;
        }

        if (watch.Seconds - lastPlayedAt < LongestSilence)
        {
            clock.Follow(playedSeconds);
        }
    }

    /// <summary>Takes the picture that should be on the screen now, or gives null when the one that is there stays.</summary>
    /// <remarks>
    /// A picture is due half of its time early, but left out only when it is more than its whole time late. Without this difference, small
    /// changes of the clock would show one picture twice and leave out the next one, again and again.
    /// </remarks>
    private VideoPicture? TakeDuePicture()
    {
        double now = clock.Seconds;
        VideoPicture? chosen = null;
        double latestStart = now + (pictures.SecondsPerPicture / 2);

        while (pictures.Peek() is VideoPicture next && next.Seconds <= latestStart)
        {
            if (chosen is not null)
            {
                pictures.Return(chosen);
            }

            chosen = pictures.Take();
            latestStart = now - pictures.SecondsPerPicture;
        }

        return chosen;
    }

    private void ShowAgainOrRest()
    {
        if (screen.IsMinimized)
        {
            screen.Rest();
        }
        else
        {
            screen.ShowAgain();
        }
    }
}
