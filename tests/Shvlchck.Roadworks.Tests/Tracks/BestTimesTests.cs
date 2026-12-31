// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests.Tracks;

public sealed class BestTimesTests : IDisposable
{
    private readonly GameData data = GameData.OpenFolder(TestFiles.GameFolder);

    public void Dispose()
    {
        data.Dispose();
    }

    [Fact]
    public void OnlyAShorterLapIsKeptAndItIsThereAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        BestTimes times = new(data, new SafePlayerFiles(files));

        Assert.Null(times.GetLap("tracks/a.json"));
        Assert.True(times.OfferLap("tracks/a.json", 61.5));
        Assert.False(times.OfferLap("tracks/a.json", 61.5));
        Assert.False(times.OfferLap("tracks/a.json", 70.0));
        Assert.True(times.OfferLap("tracks/a.json", 60.25));
        Assert.True(times.OfferLap("tracks/b.json", 90.0));

        BestTimes afterRestart = new(data, new SafePlayerFiles(files));
        Assert.Equal(60.25, afterRestart.GetLap("tracks/a.json"));
        Assert.Equal(90.0, afterRestart.GetLap("tracks/b.json"));
    }

    [Fact]
    public void ARaceIsComparedOnlyWithRacesOfAsManyLaps()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        BestTimes times = new(data, new SafePlayerFiles(files));
        times.OfferLap("tracks/a.json", 61.5);

        Assert.True(times.OfferRace("tracks/a.json", 3, 190.0));
        Assert.False(times.OfferRace("tracks/a.json", 3, 190.0));
        Assert.True(times.OfferRace("tracks/a.json", 1, 63.0));

        BestTimes afterRestart = new(data, new SafePlayerFiles(files));
        Assert.Equal(190.0, afterRestart.GetRace("tracks/a.json", 3));
        Assert.Equal(63.0, afterRestart.GetRace("tracks/a.json", 1));
        Assert.Null(afterRestart.GetRace("tracks/a.json", 2));
        Assert.Null(afterRestart.GetRace("tracks/b.json", 3));
        Assert.Equal(61.5, afterRestart.GetLap("tracks/a.json"));
    }

    /// <summary>The files are as the game wrote them before the engine kept the times, without and with races.</summary>
    [Theory]
    [InlineData("""{ "formatVersion": 1, "seconds": { "tracks/a.json": 61.5 } }""", null)]
    [InlineData(
        """{ "formatVersion": 1, "seconds": { "tracks/a.json": 61.5 }, "races": [ { "track": "tracks/a.json", "laps": 3, "seconds": 190.25 } ] }""",
        190.25)]
    public void TimesFromBeforeAreStillThereAndTheirFileStaysAsItIs(string old, double? race)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck-best-times-").FullName;

        try
        {
            string oldPath = Path.Combine(folder, BestTimesFile.FileName);
            File.WriteAllText(oldPath, old);
            PlayerFiles files = PlayerFiles.InFolder(folder);
            BestTimes times = new(data, new SafePlayerFiles(files));

            Assert.Equal((61.5, race), (times.GetLap("tracks/a.json"), times.GetRace("tracks/a.json", 3)));
            Assert.Null(times.GetRace("tracks/a.json", 2));
            Assert.True(times.OfferLap("tracks/a.json", 60));

            BestTimes restarted = new(data, new SafePlayerFiles(files));
            Assert.Equal((60d, race), (restarted.GetLap("tracks/a.json"), restarted.GetRace("tracks/a.json", 3)));
            Assert.Equal(old, File.ReadAllText(oldPath));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{ "formatVersion": 1, "seconds": { "tracks/a.json": 61.5 }, "races": [ { "laps": 0 } ] }""")]
    public void ADamagedFileFromBeforeStopsNothing(string old)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck-best-times-").FullName;

        try
        {
            string oldPath = Path.Combine(folder, BestTimesFile.FileName);
            File.WriteAllText(oldPath, old);
            SafePlayerFiles files = new(PlayerFiles.InFolder(folder), TextWriter.Null);
            BestTimes times = new(data, files);

            Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
            Assert.True(times.OfferLap("tracks/a.json", 60));
            Assert.Equal(old, File.ReadAllText(oldPath));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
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
