// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Tips.Tests;

/// <summary>Tips that show once, one at a time, and are kept for the player.</summary>
public sealed class FirstTimeTipsTests : IDisposable
{
    private const int StepsPerSecond = 10;
    private const int StepsToStay = 30;
    private const int StepsBetween = 20;

    private const string Usual = """
        {
          "formatVersion": 1,
          "secondsToStay": 3,
          "secondsBetween": 2,
          "tips": [
            { "name": "door", "text": "Open the door." },
            { "name": "jump", "text": "Jump over it." },
            { "name": "walk", "text": "Walk around." }
          ]
        }
        """;

    private readonly TemporaryFolder gameFolder = new();
    private readonly TemporaryFolder playerFolder = new();
    private readonly StringWriter warnings = new();
    private readonly SafePlayerFiles files;

    public FirstTimeTipsTests()
    {
        files = new SafePlayerFiles(PlayerFiles.InFolder(playerFolder.FullPath), warnings);
    }

    private string PlayerPath => playerFolder.PathTo(FirstTimeTips.PlayerFileName);

    public void Dispose()
    {
        gameFolder.Dispose();
        playerFolder.Dispose();
        warnings.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((TipsFile.Format.CreateSchema(), "schemas/tips.schema.json"));
    }

    [Fact]
    public void NothingShowsUntilATipIsNeeded()
    {
        FirstTimeTips tips = Open();
        Step(tips, 100);

        Assert.Null(tips.Current);
        Assert.Null(tips.Text);
        Assert.True(tips.AreOn);
        Assert.False(File.Exists(PlayerPath));
    }

    [Fact]
    public void TheMostImportantOneShowsFirstAndTheOthersWait()
    {
        FirstTimeTips tips = Open();

        Step(tips, 1, "walk", "jump");
        Assert.Equal(("jump", "Jump over it."), (tips.Current, tips.Text));

        // A more important one does not push away what somebody is reading.
        Step(tips, 1, "door", "walk");
        Assert.Equal("jump", tips.Current);

        tips.Close();
        Assert.Null(tips.Current);
        Step(tips, StepsBetween - 1, "door", "walk");
        Assert.Null(tips.Current);
        Step(tips, 1, "door", "walk");
        Assert.Equal("door", tips.Current);
    }

    [Fact]
    public void ATipThatIsNoLongerNeededDoesNotWait()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump", "walk");
        tips.Close();

        Step(tips, 100);

        Assert.Null(tips.Current);
        Assert.False(tips.WasRead("walk"));
    }

    [Fact]
    public void ATipShowsOnlyOnceAlsoAfterARestart()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        tips.Close();
        Step(tips, 200, "jump");
        Assert.Null(tips.Current);

        FirstTimeTips restarted = Open();
        Step(restarted, 200, "jump");

        Assert.Null(restarted.Current);
        Assert.True(restarted.WasRead("jump"));
        Step(restarted, 1, "jump", "walk");
        Assert.Equal("walk", restarted.Current);
    }

    [Fact]
    public void ATipThatWasThereLongEnoughIsRead()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        Step(tips, StepsToStay - 1);
        Assert.Equal("jump", tips.Current);

        Step(tips, 1);

        Assert.Null(tips.Current);
        Assert.True(Open().WasRead("jump"));
    }

    [Fact]
    public void WithoutATimeATipStaysUntilItIsClosed()
    {
        FirstTimeTips tips = Open(Usual.Replace("\"secondsToStay\": 3", "\"secondsToStay\": 0", StringComparison.Ordinal));
        Step(tips, 1, "jump");
        Step(tips, 5000);

        Assert.Equal("jump", tips.Current);
    }

    [Fact]
    public void AnInterruptedTipComesAgain()
    {
        FirstTimeTips tips = Open();
        Step(tips, 5, "jump");
        tips.Interrupt();

        Assert.Null(tips.Current);
        Assert.False(tips.WasRead("jump"));
        Step(tips, 1, "jump");
        Assert.Equal("jump", tips.Current);
    }

    [Fact]
    public void TurnedOffNothingShowsAndTurnedOnAgainAllBeginAnew()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        tips.Close();
        Step(tips, StepsBetween, "walk");
        Assert.Equal("walk", tips.Current);

        tips.AreOn = false;
        Assert.Null(tips.Current);
        FirstTimeTips restarted = Open();
        Assert.False(restarted.AreOn);
        Step(restarted, 100, "door", "jump", "walk");
        Assert.Null(restarted.Current);
        Assert.True(restarted.WasRead("jump"));

        restarted.AreOn = true;
        Step(restarted, 1, "jump");
        Assert.Equal("jump", restarted.Current);
        Assert.False(Open().WasRead("jump"));
    }

    [Fact]
    public void ATipThatTheGameNoLongerHasStaysInTheFile()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        tips.Close();

        FirstTimeTips without = Open(Usual.Replace("\"jump\"", "\"other\"", StringComparison.Ordinal));
        Step(without, 1, "walk");
        without.Close();

        Assert.True(Open().WasRead("jump"));
        Assert.True(Open().WasRead("walk"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"formatVersion\": 1, \"areOn\": ")]
    [InlineData("{ \"formatVersion\": 9, \"areOn\": false, \"read\": [] }")]
    public void ADamagedFileStartsAnewAndIsKept(string contents)
    {
        File.WriteAllText(PlayerPath, contents);

        FirstTimeTips tips = Open();

        Assert.True(tips.AreOn);
        Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
        Step(tips, 1, "jump");
        tips.Close();
        Assert.Equal(contents, File.ReadAllText(PlayerPath + ".unreadable"));
        Assert.True(Open().WasRead("jump"));
    }

    /// <summary>A folder in the place of the file makes the write fail on every system, the way a full disk does.</summary>
    [Fact]
    public void ATipThatCannotBeKeptIsStillReadUntilTheEnd()
    {
        Directory.CreateDirectory(PlayerPath);
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        tips.Close();

        Assert.Equal(PlayerFileProblem.NotSaved, files.Problem);
        Assert.True(tips.WasRead("jump"));
    }

    [Fact]
    public void MistakesInTheFileAreFoundAtTheStart()
    {
        string wrong = Usual
            .Replace("\"walk\"", "\"door\"", StringComparison.Ordinal)
            .Replace("Jump over it.", " ", StringComparison.Ordinal);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Open(wrong, ["jump", "swim"]));

        Assert.Equal("SHV41001", mistake.Code);
        Assert.Contains("tips.json, line 8, column 15: The tip 'door' is there twice.", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("The tip 'jump' says nothing.", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("The game uses the tip 'swim', which is not there.", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongNameInTheCodeIsReportedWithTheRightOnes()
    {
        FirstTimeTips tips = Open();

        Assert.Contains("door, jump, walk", Assert.Throws<ArgumentException>(() => tips.Need("jmup")).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => tips.WasRead("jmup"));
    }

    [Fact]
    public void TheStateReportSaysWhatShowsAndWhatWasRead()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");
        tips.Close();
        Step(tips, StepsBetween, "walk");
        GameState state = new();

        tips.ReportState(state);

        Assert.Contains("\"current\": \"walk\"", state.ToJson(), StringComparison.Ordinal);
        Assert.Contains("\"read\": \"jump\"", state.ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        FirstTimeTips tips = Open();
        Step(tips, 1, "jump");

        GarbageCheck.AssertMakesNone(() =>
        {
            tips.Need("door");
            tips.Need("walk");
            tips.Step();
        });
    }

    private static void Step(FirstTimeTips tips, int steps, params string[] needed)
    {
        for (int step = 0; step < steps; step++)
        {
            foreach (string name in needed)
            {
                tips.Need(name);
            }

            tips.Step();
        }
    }

    private FirstTimeTips Open(string contents = Usual, IReadOnlyList<string>? names = null)
    {
        File.WriteAllText(gameFolder.PathTo("tips.json"), contents);
        using GameData data = GameData.OpenFolder(gameFolder.FullPath);
        return FirstTimeTips.Load(data, "tips.json", files, StepsPerSecond, names);
    }
}
