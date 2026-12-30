// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Games.MarbleRun;
using Shvlchck.Games.MarbleRun.Files;
using Shvlchck.Records;

namespace Shvlchck.MarbleRun.Tests;

public sealed class BestTimesTests : IDisposable
{
    private const string FirstCourse = "courses/first.json";
    private const string SecondCourse = "courses/second.json";

    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-best-times-").FullName;
    private readonly StringWriter warnings = new();

    private readonly GameData data = GameData.Open(typeof(MarbleRunGame).Assembly);

    private string FilePath => Path.Combine(folder, GameRecords.ResultsFileName);

    private string OldFilePath => Path.Combine(folder, BestTimesFile.FileName);

    public void Dispose()
    {
        data.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void OnlyTheShortestTimeOfEachCourseIsKept()
    {
        BestTimes times = new(data, OpenFiles());
        Assert.Null(times.Get(FirstCourse));

        Assert.True(times.Offer(FirstCourse, 40.5));
        Assert.False(times.Offer(FirstCourse, 40.5));
        Assert.False(times.Offer(FirstCourse, 41));
        Assert.True(times.Offer(FirstCourse, 40.4));
        Assert.True(times.Offer(SecondCourse, 90));

        BestTimes restarted = new(data, OpenFiles());
        Assert.Equal((40.4, 90d), (restarted.Get(FirstCourse), restarted.Get(SecondCourse)));
        Assert.Empty(warnings.ToString());
    }

    [Fact]
    public void ADamagedFileStartsAnewAndIsKept()
    {
        File.WriteAllText(FilePath, """{ "formatVersion": 1, "lists": [ { "name": "times" } ] }""");
        SafePlayerFiles files = OpenFiles();

        BestTimes times = new(data, files);

        Assert.Null(times.Get(FirstCourse));
        Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
        Assert.True(times.Offer(FirstCourse, 12));
        Assert.Equal(12d, new BestTimes(data, OpenFiles()).Get(FirstCourse));
        Assert.True(File.Exists(FilePath + ".unreadable"));
    }

    /// <summary>A folder in the place of the file makes the write fail on every system, the way a full disk does.</summary>
    [Fact]
    public void ATimeThatCannotBeSavedStillCountsUntilTheEnd()
    {
        Directory.CreateDirectory(FilePath);
        SafePlayerFiles files = OpenFiles();
        BestTimes times = new(data, files);

        Assert.True(times.Offer(FirstCourse, 12));

        Assert.Equal(PlayerFileProblem.NotSaved, files.Problem);
        Assert.Equal(12d, times.Get(FirstCourse));
    }

    /// <summary>The file is as the game wrote it before the engine kept the times.</summary>
    [Fact]
    public void TimesFromBeforeAreStillThereAndTheirFileStaysAsItIs()
    {
        const string Old = """
            {
              "formatVersion": 1,
              "seconds": {
                "courses/first.json": 40.5,
                "courses/second.json": 90.016666666666666
              }
            }
            """;
        File.WriteAllText(OldFilePath, Old);
        BestTimes times = new(data, OpenFiles());

        Assert.Equal((40.5, 90.016666666666666), (times.Get(FirstCourse), times.Get(SecondCourse)));
        Assert.False(times.Offer(FirstCourse, 41));
        Assert.False(File.Exists(FilePath));
        Assert.True(times.Offer(FirstCourse, 30));

        // From now on the new file counts. The old one is as it was.
        BestTimes restarted = new(data, OpenFiles());
        Assert.Equal((30d, 90.016666666666666), (restarted.Get(FirstCourse), restarted.Get(SecondCourse)));
        Assert.Equal(Old, File.ReadAllText(OldFilePath));
        Assert.Empty(warnings.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{ "formatVersion": 1, "seconds": { "courses/first.json": -5 } }""")]
    public void ADamagedFileFromBeforeStopsNothingAndStaysAsItIs(string old)
    {
        File.WriteAllText(OldFilePath, old);
        SafePlayerFiles files = OpenFiles();
        BestTimes times = new(data, files);

        Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
        Assert.True(times.Offer(FirstCourse, 12));
        Assert.Equal(12d, new BestTimes(data, OpenFiles()).Get(FirstCourse));
        Assert.Equal(old, File.ReadAllText(OldFilePath));
    }

    private SafePlayerFiles OpenFiles()
    {
        return new SafePlayerFiles(PlayerFiles.InFolder(folder), warnings);
    }
}
