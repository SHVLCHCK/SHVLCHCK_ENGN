// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Records;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Records.Tests;

/// <summary>Results that are offered, kept and read again, also when a file is damaged.</summary>
public sealed class GameRecordsTests : IDisposable
{
    private const string Usual = """
        {
          "formatVersion": 1,
          "lists": [
            { "name": "scores", "better": "more", "kind": "number", "count": 3 },
            { "name": "times", "better": "less", "kind": "time", "count": 1 }
          ]
        }
        """;

    private readonly TemporaryFolder gameFolder = new();
    private readonly TemporaryFolder playerFolder = new();
    private readonly StringWriter warnings = new();
    private readonly SafePlayerFiles files;

    public GameRecordsTests()
    {
        files = new SafePlayerFiles(PlayerFiles.InFolder(playerFolder.FullPath), warnings);
    }

    private string ResultsPath => playerFolder.PathTo(GameRecords.ResultsFileName);

    public void Dispose()
    {
        gameFolder.Dispose();
        playerFolder.Dispose();
        warnings.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((RecordsFile.Format.CreateSchema(), "schemas/records.schema.json"));
    }

    [Fact]
    public void ANewPlayerHasNoResultsAndNoFile()
    {
        GameRecords records = Open();

        Assert.False(records.HasFile);
        Assert.Equal(3, records.GetCount("scores"));
        Assert.Empty(records.GetResults("scores"));
        Assert.Null(records.GetBest("times", "courses/a.json"));
        Assert.Equal(PlayerFileProblem.None, files.Problem);
        Assert.Empty(Directory.GetFiles(playerFolder.FullPath));
    }

    [Fact]
    public void ResultsHaveTheirPlaceAndTheFirstOfEqualOnesStaysAhead()
    {
        GameRecords records = Open();

        Assert.Equal(0, records.Offer("scores", 50, details: Level(1)));
        Assert.Equal(0, records.Offer("scores", 90, details: Level(2)));
        Assert.Equal(2, records.Offer("scores", 50, details: Level(3)));

        // The list is full now.
        Assert.Null(records.Offer("scores", 50, details: Level(4)));
        Assert.Null(records.Offer("scores", 10));
        Assert.Equal(1, records.Offer("scores", 70, details: Level(5)));

        (double, double?)[] expected = [(90, 2), (70, 5), (50, 1)];
        Assert.Equal(expected, records.GetResults("scores").Select(result => (result.Value, result.GetDetail("level"))));
        Assert.Equal(expected, Open().GetResults("scores").Select(result => (result.Value, result.GetDetail("level"))));
        Assert.True(Open().HasFile);
    }

    [Fact]
    public void EachPartOfAListHasItsOwnBestTime()
    {
        GameRecords records = Open();

        Assert.Equal(0, records.Offer("times", 61.5, "courses/a.json"));
        Assert.Null(records.Offer("times", 61.5, "courses/a.json"));
        Assert.Null(records.Offer("times", 70, "courses/a.json"));
        Assert.Equal(0, records.Offer("times", 60.25, "courses/a.json"));
        Assert.Equal(0, records.Offer("times", 90, "courses/b.json"));

        GameRecords restarted = Open();
        Assert.Equal((60.25, 90d, null), (restarted.GetBest("times", "courses/a.json"), restarted.GetBest("times", "courses/b.json"), restarted.GetBest("times")));
    }

    [Fact]
    public void WhatTheGameChangesLaterDoesNotChangeAResult()
    {
        GameRecords records = Open();
        Dictionary<string, double> details = new() { ["level"] = 1 };
        records.Offer("scores", 50, details: details);

        details["level"] = 9;

        Assert.Equal(1, records.GetResults("scores")[0].GetDetail("level"));
        Assert.Null(records.GetResults("scores")[0].GetDetail("lives"));
    }

    [Fact]
    public void AListThatGotShorterKeepsItsBest()
    {
        GameRecords records = Open();
        records.Offer("scores", 50);
        records.Offer("scores", 90);
        records.Offer("scores", 70);

        GameRecords shorter = Open(Usual.Replace("\"count\": 3", "\"count\": 2", StringComparison.Ordinal));

        Assert.Equal([90d, 70d], shorter.GetResults("scores").Select(result => result.Value));
        Assert.Null(shorter.Offer("scores", 60));
        Assert.Equal(1, shorter.Offer("scores", 80));
    }

    [Fact]
    public void AListThatTheGameNoLongerHasStaysInTheFile()
    {
        Open().Offer("times", 60.25, "courses/a.json");
        string withoutTimes = Usual.Replace("\"times\"", "\"other\"", StringComparison.Ordinal);

        Open(withoutTimes).Offer("scores", 10);

        GameRecords again = Open();
        Assert.Equal((60.25, 10d), (again.GetBest("times", "courses/a.json"), again.GetBest("scores")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"formatVersion\": 1, \"lists\": [ {")]
    [InlineData("{ \"formatVersion\": 7, \"lists\": [] }")]
    public void ADamagedFileStartsAnewAndIsKept(string contents)
    {
        File.WriteAllText(ResultsPath, contents);

        GameRecords records = Open();

        Assert.False(records.HasFile);
        Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
        Assert.Contains("SHV3006", warnings.ToString(), StringComparison.Ordinal);
        Assert.Equal(contents, File.ReadAllText(ResultsPath));

        records.Offer("scores", 10);
        Assert.Equal(contents, File.ReadAllText(ResultsPath + ".unreadable"));
        Assert.Equal(10, Open().GetBest("scores"));
    }

    /// <summary>A folder in the place of the file makes the write fail on every system, the way a full disk does.</summary>
    [Fact]
    public void AResultThatCannotBeSavedStillCountsUntilTheEnd()
    {
        Directory.CreateDirectory(ResultsPath);
        GameRecords records = Open();

        Assert.Equal(0, records.Offer("scores", 10));

        Assert.Equal(PlayerFileProblem.NotSaved, files.Problem);
        Assert.Equal(10, records.GetBest("scores"));
    }

    [Fact]
    public void OlderResultsAreSortedInAndSavedWithTheNextOne()
    {
        GameRecords records = Open();

        records.AddOlder("scores", [new GameResult { Value = 20 }, new GameResult { Value = 80 }]);

        Assert.Equal([80d, 20d], records.GetResults("scores").Select(result => result.Value));
        Assert.False(File.Exists(ResultsPath));
        Assert.Equal(1, records.Offer("scores", 50));
        Assert.Equal([80d, 50d, 20d], Open().GetResults("scores").Select(result => result.Value));
    }

    [Theory]
    [InlineData("scores", 1250, "1250")]
    [InlineData("scores", 12.5, "12.5")]
    [InlineData("times", 0, "0:00.00")]
    [InlineData("times", 9.999, "0:09.99")]
    [InlineData("times", 65.23, "1:05.23")]
    [InlineData("times", 1.13, "0:01.13")]
    [InlineData("times", 600, "10:00.00")]
    public void ValuesAreWrittenTheWayPlayersReadThem(string list, double value, string expected)
    {
        Assert.Equal(expected, Open().Format(list, value));
    }

    [Fact]
    public void AListThatIsThereTwiceOrMissingIsFoundAtTheStart()
    {
        File.WriteAllText(gameFolder.PathTo("records.json"), Usual.Replace("\"times\"", "\"scores\"", StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(gameFolder.FullPath);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameRecords.Load(data, "records.json", files, ["scores", "times"]));

        Assert.Equal("SHV23001", mistake.Code);
        Assert.Contains("records.json, line 5, column 15: The list 'scores' is there twice.", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("The game uses the list 'times', which is not there.", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongNameOrNumberInTheCodeIsReported()
    {
        GameRecords records = Open();

        Assert.Contains("scores, times", Assert.Throws<ArgumentException>(() => records.Offer("score", 1)).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => records.GetBest("score"));
        Assert.Throws<ArgumentOutOfRangeException>(() => records.Offer("scores", double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => records.Offer("scores", 1, details: new Dictionary<string, double> { ["level"] = double.PositiveInfinity }));
    }

    [Fact]
    public void TheStateReportHasTheBestOfEachList()
    {
        GameRecords records = Open();
        records.Offer("times", 60.25, "courses/a.json");
        GameState state = new();

        records.ReportState(state);

        Assert.Contains("\"part\": \"courses/a.json\"", state.ToJson(), StringComparison.Ordinal);
        Assert.Contains("\"best\": 60.25", state.ToJson(), StringComparison.Ordinal);
    }

    private static Dictionary<string, double> Level(int level)
    {
        return new Dictionary<string, double> { ["level"] = level };
    }

    private GameRecords Open(string lists = Usual)
    {
        File.WriteAllText(gameFolder.PathTo("records.json"), lists);
        using GameData data = GameData.OpenFolder(gameFolder.FullPath);
        return GameRecords.Load(data, "records.json", files, ["scores"]);
    }
}
