// 261230_code
// 261230_documentation
namespace Shvlchck.Videos.Tests;

public sealed class PlaybackClockTests
{
    private readonly PretendTime time = new();
    private readonly PlaybackClock clock;

    public PlaybackClockTests()
    {
        clock = new PlaybackClock(time);
    }

    [Fact]
    public void ItStandsStillUntilItRunsAndWhileItPauses()
    {
        time.Advance(1.0);
        Assert.Equal(0.0, clock.Seconds);

        clock.Run();
        time.Advance(2.0);
        clock.Pause();
        time.Advance(5.0);
        clock.Run();
        time.Advance(0.5);

        Assert.Equal(2.5, clock.Seconds, precision: 6);
    }

    [Fact]
    public void ItRunsEvenlyWhenTheSoundComesInLumps()
    {
        const double Lump = 0.02;
        clock.Run();
        double before = 0.0;

        for (int picture = 1; picture <= 600; picture++)
        {
            time.Advance(1.0 / 60.0);
            double soundSeconds = Math.Ceiling(picture / 60.0 / Lump) * Lump;
            clock.Follow(soundSeconds);

            // Within a thousandth of a second, each step is as long as one picture of the display.
            Assert.InRange(clock.Seconds - before, (1.0 / 60.0) - 0.001, (1.0 / 60.0) + 0.001);
            before = clock.Seconds;
        }

        Assert.InRange(clock.Seconds, 9.99, 10.03);
    }

    [Fact]
    public void ItFollowsSpeakersThatRunSlower()
    {
        clock.Run();

        for (int picture = 1; picture <= 6000; picture++)
        {
            time.Advance(1.0 / 60.0);
            clock.Follow(picture / 60.0 * 0.999);
        }

        Assert.Equal(99.9, clock.Seconds, tolerance: 0.01);
    }

    [Fact]
    public void ALargeDifferenceGoesAwayAtOnce()
    {
        clock.Run();
        time.Advance(3.0);
        clock.Follow(1.0);
        Assert.Equal(1.0, clock.Seconds, precision: 6);
    }

    private sealed class PretendTime : TimeProvider
    {
        private long ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            return ticks;
        }

        public void Advance(double seconds)
        {
            ticks += (long)Math.Round(seconds * TimestampFrequency);
        }
    }
}
