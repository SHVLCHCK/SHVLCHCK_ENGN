// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.Engine.Tests;

/// <summary>What a player is told and asked when a portable game starts. All folders are made for the test.</summary>
public sealed class PlayerFilesOpenerTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly List<string> notices = [];
    private readonly List<string> questions = [];
    private bool? answer;

    public PlayerFilesOpenerTests()
    {
        Directory.CreateDirectory(OwnFolder);
        Directory.CreateDirectory(ProgramFolder);
        File.WriteAllText(OwnSave, "a save");
    }

    private string OwnFolder => folder.PathTo("own");

    private string OwnSave => Path.Combine(OwnFolder, "progress.json");

    private string ProgramFolder => folder.PathTo("Star");

    private string DataFolder => Path.Combine(ProgramFolder, "data");

    private string PortableSave => Path.Combine(DataFolder, "save", "progress.json");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AGameWithoutTheFolderSaysNothing()
    {
        PlayerFiles files = Open();

        Assert.False(files.IsPortable);
        Assert.Empty(notices);
        Assert.Empty(questions);
    }

    [Fact]
    public void APortableGameSaysNothing()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PortableSave)!);
        File.WriteAllText(PortableSave, "another save");

        Assert.True(Open().IsPortable);
        Assert.Empty(notices);
        Assert.Empty(questions);
        Assert.Equal("another save", File.ReadAllText(PortableSave));
    }

    [Fact]
    public void ThePlayerCanCopyTheirSaves()
    {
        Directory.CreateDirectory(DataFolder);
        answer = true;

        Assert.True(Open().IsPortable);
        Assert.Contains("The data folder beside Star is still empty", Assert.Single(questions));
        Assert.Equal("a save", File.ReadAllText(PortableSave));
        Assert.True(File.Exists(OwnSave));
        Assert.Empty(notices);
    }

    [Fact]
    public void ThePlayerCanStartAnew()
    {
        Directory.CreateDirectory(DataFolder);
        answer = false;

        Assert.True(Open().IsPortable);
        Assert.False(File.Exists(PortableSave));
        Assert.True(File.Exists(OwnSave));
    }

    [Fact]
    public void WithoutAnAnswerNothingChanges()
    {
        Directory.CreateDirectory(DataFolder);
        answer = null;

        Assert.False(Open().IsPortable);
        Assert.False(File.Exists(PortableSave));
    }

    [Fact]
    public void ACopyThatFailsIsExplained()
    {
        Directory.CreateDirectory(DataFolder);
        answer = true;

        using (new FileStream(OwnSave, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.False(Open().IsPortable);
        }

        Assert.Contains("Nothing is lost, and Star goes on with the ones in your own folder.", Assert.Single(notices));
        Assert.Equal("a save", File.ReadAllText(OwnSave));
    }

    [Fact]
    public void AFolderThatCannotBeWrittenIsExplainedOnce()
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(Path.Combine(DataFolder, "config"), "");

        Assert.False(Open().IsPortable);
        Assert.Contains("nothing can be written into it", Assert.Single(notices));
        Assert.Contains("none of the changes in data/game", notices[0]);
        Assert.Empty(questions);
    }

    /// <summary>The folder mods is only read, so it counts where nothing can be written.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChangedFilesCountFromTheFirstOneOn(bool isReadOnly)
    {
        using TestGameData game = new();
        Directory.CreateDirectory(Path.Combine(ProgramFolder, "mods"));
        File.WriteAllText(Path.Combine(ProgramFolder, "mods", "input.json"), """{ "formatVersion": 1, "actions": { "fly": ["keyF"] } }""");
        Directory.CreateDirectory(DataFolder);
        answer = false;

        if (isReadOnly)
        {
            File.WriteAllText(Path.Combine(DataFolder, "config"), "");
        }

        Open(game.Data);

        Assert.Equal(["fly"], game.Data.ReadInputFile()!.Actions.Keys);
        Assert.Equal(!isReadOnly, File.Exists(Path.Combine(DataFolder, "game", "input.json")));
    }

    private PlayerFiles Open(GameData? data = null)
    {
        return new PlayerFilesOpener(ShowNotice, Ask).Open(PlayerFiles.InFoldersBeforeStart(OwnFolder, ProgramFolder, data), "Star");

        bool ShowNotice(string title, string message)
        {
            notices.Add(message);
            return true;
        }

        bool? Ask(string title, string question, string yes, string no)
        {
            questions.Add(question);
            return answer;
        }
    }
}
