// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests.Tracks;

public sealed class BestTimesTests
{
    [Fact]
    public void OnlyAShorterLapIsKeptAndItIsThereAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        BestTimes times = new(new SafePlayerFiles(files));

        Assert.Null(times.GetLap("tracks/a.json"));
        Assert.True(times.OfferLap("tracks/a.json", 61.5));
        Assert.False(times.OfferLap("tracks/a.json", 61.5));
        Assert.False(times.OfferLap("tracks/a.json", 70.0));
        Assert.True(times.OfferLap("tracks/a.json", 60.25));
        Assert.True(times.OfferLap("tracks/b.json", 90.0));

        BestTimes afterRestart = new(new SafePlayerFiles(files));
        Assert.Equal(60.25, afterRestart.GetLap("tracks/a.json"));
        Assert.Equal(90.0, afterRestart.GetLap("tracks/b.json"));
    }

    [Fact]
    public void ARaceIsComparedOnlyWithRacesOfAsManyLaps()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        BestTimes times = new(new SafePlayerFiles(files));
        times.OfferLap("tracks/a.json", 61.5);

        Assert.True(times.OfferRace("tracks/a.json", 3, 190.0));
        Assert.False(times.OfferRace("tracks/a.json", 3, 190.0));
        Assert.True(times.OfferRace("tracks/a.json", 1, 63.0));

        BestTimes afterRestart = new(new SafePlayerFiles(files));
        Assert.Equal(190.0, afterRestart.GetRace("tracks/a.json", 3));
        Assert.Equal(63.0, afterRestart.GetRace("tracks/a.json", 1));
        Assert.Null(afterRestart.GetRace("tracks/a.json", 2));
        Assert.Null(afterRestart.GetRace("tracks/b.json", 3));
        Assert.Equal(61.5, afterRestart.GetLap("tracks/a.json"));
    }

    /// <summary>A player's file from before there were best races must not lose its laps.</summary>
    [Fact]
    public void AnOlderFileWithoutRacesKeepsItsLaps()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        files.Write(
            BestTimesFile.FileName,
            new BestTimesFile { Seconds = new Dictionary<string, double> { ["tracks/a.json"] = 61.5 } },
            BestTimesFile.Format);

        BestTimes times = new(new SafePlayerFiles(files));

        Assert.Equal(61.5, times.GetLap("tracks/a.json"));
        Assert.Null(times.GetRace("tracks/a.json", 3));
    }

    [Theory]
    [InlineData(0.0, "0:00.00")]
    [InlineData(9.999, "0:09.99")]
    [InlineData(65.23, "1:05.23")]
    [InlineData(600.0, "10:00.00")]
    public void AClockShowsMinutesSecondsAndHundredths(double seconds, string expected)
    {
        Assert.Equal(expected, ClockText.Format(seconds));
    }
}
