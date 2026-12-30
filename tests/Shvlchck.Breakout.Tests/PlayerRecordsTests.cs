// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Games.Breakout;
using Shvlchck.Games.Breakout.Files;
using Shvlchck.Games.Breakout.Menus;
using Shvlchck.Menus;
using Shvlchck.Records;

namespace Shvlchck.Breakout.Tests;

public sealed class PlayerRecordsTests : IDisposable
{
    private static readonly PlayerSettings NewPlayer = new() { MusicVolume = 50, EffectsVolume = 50, IsFullScreen = false };

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter warnings = new();
    private readonly GameData data = GameData.Open(typeof(BreakoutGame).Assembly);

    public void Dispose()
    {
        folder.Dispose();
        data.Dispose();
    }

    [Fact]
    public void ANewPlayerHasNoFilesAndNoWarnings()
    {
        PlayerRecords records = Open();

        Assert.Equal(NewPlayer, records.Settings.Current);
        Assert.Empty(records.HighScores);
        Assert.Equal(PlayerFileProblem.None, records.Problem);
        Assert.Empty(Directory.GetFiles(folder.FullPath));
    }

    [Fact]
    public void TheBestScoresAreKeptInOrder()
    {
        PlayerRecords records = Open();

        Assert.Equal(0, records.AddScore(50, level: 1));
        Assert.Equal(0, records.AddScore(90, level: 2));
        Assert.Equal(2, records.AddScore(50, level: 3));
        Assert.Equal(3, records.AddScore(30, level: 4));
        Assert.Equal(4, records.AddScore(30, level: 5));
        Assert.Null(records.AddScore(30, level: 6));
        Assert.Equal(1, records.AddScore(70, level: 7));
        Assert.Null(records.AddScore(0, level: 1));

        Assert.Equal([(90, 2), (70, 7), (50, 1), (50, 3), (30, 4)], Open().HighScores.Select(score => (score.Score, score.Level)));
    }

    [Fact]
    public void AGameWithoutPointsIsNoHighScore()
    {
        Assert.Null(Open().AddScore(0, level: 1));
    }

    [Fact]
    public void DamagedFilesAreKeptAndTheGameStartsAnyway()
    {
        File.WriteAllText(folder.PathTo(GameRecords.ResultsFileName), "{ \"formatVersion\": 1, \"lists\": [ {");
        File.WriteAllText(folder.PathTo(PlayerSettings.FileName), "{ \"formatVersion\": 1, \"musicVolume\": 900 }");

        PlayerRecords records = Open();

        Assert.Equal(PlayerFileProblem.Unreadable, records.Problem);
        Assert.Equal(NewPlayer, records.Settings.Current);
        Assert.Contains("SHV3006", warnings.ToString());

        records.AddScore(10, level: 1);
        Assert.Single(Open().HighScores);
        Assert.True(File.Exists(folder.PathTo(GameRecords.ResultsFileName + ".unreadable")));
    }

    [Fact]
    public void AFileThatCannotBeWrittenIsReportedAndTheListGoesOn()
    {
        // A folder is in the place of the file.
        Directory.CreateDirectory(folder.PathTo(GameRecords.ResultsFileName));
        PlayerRecords records = Open();

        Assert.Equal(0, records.AddScore(10, level: 1));

        Assert.Equal(PlayerFileProblem.NotSaved, records.Problem);
        Assert.Single(records.HighScores);
    }

    /// <summary>The file is as the game wrote it before the engine kept the scores.</summary>
    [Fact]
    public void ScoresFromBeforeAreStillThereAndTheirFileStaysAsItIs()
    {
        const string Old = """
            {
              "formatVersion": 1,
              "scores": [
                { "score": 1250, "level": 3 },
                { "score": 60, "level": 1 },
                { "score": 60, "level": 2 }
              ]
            }
            """;
        string oldPath = folder.PathTo(HighScoresFile.FileName);
        File.WriteAllText(oldPath, Old);
        PlayerRecords records = Open();

        Assert.Equal([(1250, 3), (60, 1), (60, 2)], records.HighScores.Select(score => (score.Score, score.Level)));
        Assert.Equal(1, records.AddScore(100, level: 4));

        // From now on the new file counts, so the old scores are not added again.
        Assert.Equal([(1250, 3), (100, 4), (60, 1), (60, 2)], Open().HighScores.Select(score => (score.Score, score.Level)));
        Assert.Equal(Old, File.ReadAllText(oldPath));
        Assert.Empty(warnings.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{ "formatVersion": 1, "scores": [ { "score": 0, "level": 1 } ] }""")]
    public void ADamagedFileFromBeforeStopsNothingAndStaysAsItIs(string old)
    {
        string oldPath = folder.PathTo(HighScoresFile.FileName);
        File.WriteAllText(oldPath, old);
        PlayerRecords records = Open();

        Assert.Equal(PlayerFileProblem.Unreadable, records.Problem);
        Assert.Empty(records.HighScores);
        Assert.Equal(0, records.AddScore(10, level: 1));
        Assert.Equal(old, File.ReadAllText(oldPath));
    }

    private PlayerRecords Open()
    {
        return new PlayerRecords(data, new SafePlayerFiles(PlayerFiles.InFolder(folder.FullPath), warnings), NewPlayer);
    }
}
