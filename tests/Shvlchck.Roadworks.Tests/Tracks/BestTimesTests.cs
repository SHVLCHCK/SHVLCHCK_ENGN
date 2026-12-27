// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests.Tracks;

public sealed class BestTimesTests
{
    [Fact]
    public void OnlyAShorterLapIsKeptAndItIsThereAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        BestTimes times = new(new SafePlayerFiles(files));

        Assert.Null(times.Get("tracks/a.json"));
        Assert.True(times.Offer("tracks/a.json", 61.5));
        Assert.False(times.Offer("tracks/a.json", 61.5));
        Assert.False(times.Offer("tracks/a.json", 70.0));
        Assert.True(times.Offer("tracks/a.json", 60.25));
        Assert.True(times.Offer("tracks/b.json", 90.0));

        BestTimes afterRestart = new(new SafePlayerFiles(files));
        Assert.Equal(60.25, afterRestart.Get("tracks/a.json"));
        Assert.Equal(90.0, afterRestart.Get("tracks/b.json"));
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
