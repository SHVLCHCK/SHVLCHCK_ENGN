// 261230_code
// 261230_documentation
using Shvlchck.Engine.Intro;
using Shvlchck.Videos;

namespace Shvlchck.Engine.Tests.Intro;

/// <summary>Plays pretend videos on a pretend display with 60 pictures a second.</summary>
public sealed class IntroPlaybackTests
{
    private const double PictureSeconds = 1.0 / 60.0;

    private readonly FakeClock clock = new();
    private readonly PretendScreen screen;
    private readonly PretendSound sound;

    public IntroPlaybackTests()
    {
        screen = new PretendScreen(clock);
        sound = new PretendSound(clock);
    }

    [Fact]
    public void AVideoPlaysToItsEndAndShowsEveryPictureOnce()
    {
        PretendVideo video = new(240);

        Assert.Equal(IntroEnd.Finished, Play(video));

        Assert.Equal(Enumerable.Range(0, 240), screen.ShownPictures);
        Assert.Equal(0, video.PicturesAway);
        Assert.InRange(screen.Seconds, 4.0, 4.1);
    }

    [Fact]
    public void PicturesAreNeverFarFromTheSound()
    {
        sound.Speed = 0.995;
        screen.WhenShown = number => Assert.InRange((number * PictureSeconds) - (sound.PlayedSeconds ?? 0.0), -0.04, 0.03);

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(900)));
        Assert.True(screen.ShownPictures.Count > 890);
    }

    [Fact]
    public void WithoutSpeakersTheClockOfTheComputerCounts()
    {
        sound.HasSpeakers = false;

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(240)));
        Assert.InRange(screen.Seconds, 4.0, 4.1);
    }

    [Fact]
    public void SpeakersThatStopDoNotStopTheVideo()
    {
        sound.StopsAt = 1.0;

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(240)));
        Assert.InRange(screen.Seconds, 4.0, 4.6);
    }

    [Theory]
    [InlineData(144)]
    [InlineData(75)]
    [InlineData(30)]
    public void OtherDisplaysShowItAtTheSameSpeed(int picturesPerSecond)
    {
        screen.PicturesPerSecond = picturesPerSecond;

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(240)));
        Assert.InRange(screen.Seconds, 3.99, 4.1);
        Assert.Equal(screen.ShownPictures.Order(), screen.ShownPictures);
        Assert.InRange(screen.ShownPictures.Count, picturesPerSecond >= 60 ? 239 : 118, 240);
    }

    [Fact]
    public void AnyPressSkipsIt()
    {
        screen.PressesAt = [1.0];

        Assert.Equal(IntroEnd.Skipped, Play(new PretendVideo(240)));
        Assert.InRange(screen.Seconds, 1.0, 1.1);
    }

    [Fact]
    public void APressBeforeTheFirstPictureSkipsNothing()
    {
        screen.PressesAt = [0.1, 0.2];

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(240) { FirstReadyAt = () => screen.Seconds > 0.5 }));
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(2.0)]
    public void ClosingTheWindowEndsIt(double seconds)
    {
        screen.ClosesAt = seconds;

        Assert.Equal(IntroEnd.WindowClosed, Play(new PretendVideo(240) { FirstReadyAt = () => screen.Seconds > 0.5 }));
        Assert.InRange(screen.Seconds, seconds, seconds + 0.1);
    }

    [Fact]
    public void WithoutAFirstPictureTheGameStartsAfterTwoSeconds()
    {
        Assert.Equal(IntroEnd.NoPicture, Play(new PretendVideo(240) { FirstReadyAt = () => false }));
        Assert.InRange(screen.Seconds, 2.0, 2.1);
        Assert.Empty(screen.ShownPictures);
    }

    [Fact]
    public void ASlowComputerLeavesPicturesOut()
    {
        // The decoder gives several pictures at once, and then none for a while.
        PretendVideo video = new(240) { IsReady = number => number * PictureSeconds <= Math.Floor(screen.Seconds * 4.0) / 4.0 };

        Assert.Equal(IntroEnd.Finished, Play(video));
        Assert.InRange(screen.Seconds, 4.0, 4.4);
        Assert.True(screen.ShownPictures.Count < 100);
        Assert.Equal(0, video.PicturesAway);
    }

    [Fact]
    public void ADecoderThatStopsEndsItTwoSecondsLater()
    {
        Assert.Equal(IntroEnd.TooSlow, Play(new PretendVideo(240) { IsReady = number => number < 60 }));
        Assert.InRange(screen.Seconds, 2.9, 3.2);
    }

    [Fact]
    public void NothingCanMakeItMuchLongerThanTheVideo()
    {
        // The pictures follow speakers that are far too slow.
        sound.Speed = 0.3;

        Assert.Equal(IntroEnd.TooLong, Play(new PretendVideo(240)));
        Assert.InRange(screen.Seconds, 7.0, 7.1);
    }

    [Fact]
    public void AMinimizedWindowPausesIt()
    {
        screen.IsMinimizedBetween = (1.0, 21.0);

        Assert.Equal(IntroEnd.Finished, Play(new PretendVideo(240)));
        Assert.Equal(Enumerable.Range(0, 240), screen.ShownPictures);
        Assert.InRange(screen.Seconds, 24.0, 24.3);
        Assert.InRange(sound.PlayedSeconds ?? 0.0, 3.9, 4.3);
    }

    [Fact]
    public void AnErrorOfTheDecoderComesOut()
    {
        PretendVideo video = new(240) { FailsAt = 30 };

        Assert.Throws<InvalidOperationException>(() => Play(video));
        Assert.InRange(screen.ShownPictures.Count, 29, 30);
    }

    private IntroEnd Play(PretendVideo video)
    {
        return new IntroPlayback(video, screen, sound, clock).Run();
    }

    private sealed class PretendVideo(int pictureCount) : IPictureSource
    {
        private int nextNumber;

        public Func<bool> FirstReadyAt { get; init; } = () => true;

        public Func<int, bool> IsReady { get; init; } = _ => true;

        public int FailsAt { get; init; } = int.MaxValue;

        public int PicturesAway { get; private set; }

        public double Seconds => pictureCount * PictureSeconds;

        public double SecondsPerPicture => PictureSeconds;

        public bool IsFinished => nextNumber == pictureCount;

        public VideoPicture? Peek()
        {
            if (nextNumber == FailsAt)
            {
                throw new InvalidOperationException("The decoder failed.");
            }

            return !IsFinished && FirstReadyAt() && IsReady(nextNumber)
                ? new VideoPicture(2, 2) { Seconds = nextNumber * PictureSeconds }
                : null;
        }

        public VideoPicture Take()
        {
            VideoPicture picture = Peek()!;
            nextNumber++;
            PicturesAway++;
            return picture;
        }

        public void Return(VideoPicture picture)
        {
            PicturesAway--;
        }
    }

    /// <summary>Each picture takes as long as on a real display, and that is the only time that passes.</summary>
    private sealed class PretendScreen(FakeClock clock) : IIntroScreen
    {
        private readonly long start = clock.GetTimestamp();
        private int pressCount;

        public int PicturesPerSecond { get; set; } = 60;

        public double[] PressesAt { get; set; } = [];

        public double ClosesAt { get; set; } = double.MaxValue;

        public (double Start, double End) IsMinimizedBetween { get; set; } = (double.MaxValue, double.MaxValue);

        public Action<int>? WhenShown { get; set; }

        public List<int> ShownPictures { get; } = [];

        public double Seconds => clock.GetElapsedTime(start).TotalSeconds;

        public bool IsCloseRequested => Seconds >= ClosesAt;

        public bool IsMinimized => Seconds >= IsMinimizedBetween.Start && Seconds < IsMinimizedBetween.End;

        public bool ReadInput()
        {
            int countNow = PressesAt.Count(press => press <= Seconds);
            bool wasSomethingPressed = countNow > pressCount;
            pressCount = countNow;
            return wasSomethingPressed;
        }

        public void Show(VideoPicture picture)
        {
            int number = (int)Math.Round(picture.Seconds / PictureSeconds);
            ShownPictures.Add(number);
            WhenShown?.Invoke(number);
            ShowAgain();
        }

        public void ShowAgain()
        {
            clock.AdvanceSeconds(1.0 / PicturesPerSecond);
        }

        public void Rest()
        {
            clock.AdvanceSeconds(0.1);
        }
    }

    /// <summary>Speakers that take their samples in lumps, as real ones do.</summary>
    private sealed class PretendSound(FakeClock clock) : IIntroSound
    {
        private const double Lump = 0.01;

        private double secondsBefore;
        private long? startedAt;

        public bool HasSpeakers { get; set; } = true;

        public double Speed { get; set; } = 1.0;

        public double StopsAt { get; set; } = double.MaxValue;

        public double? PlayedSeconds => HasSpeakers ? Math.Min(Math.Ceiling(Taken / Lump) * Lump, StopsAt) : null;

        private double Taken => secondsBefore + (startedAt is long start ? clock.GetElapsedTime(start).TotalSeconds * Speed : 0.0);

        public void Play()
        {
            startedAt ??= clock.GetTimestamp();
        }

        public void Pause()
        {
            secondsBefore = Taken;
            startedAt = null;
        }
    }
}
