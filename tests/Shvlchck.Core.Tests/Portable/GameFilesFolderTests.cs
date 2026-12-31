// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Core.Tests.Changes;
using Shvlchck.Core.Tests.Data;

namespace Shvlchck.Core.Tests.Portable;

/// <summary>The game's own files beside a portable game, and what an update of the game does with them.</summary>
public sealed class GameFilesFolderTests : IDisposable
{
    private const string LevelName = PortableTestGame.LevelName;

    private readonly PortableTestGame game = new();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void APortableGameHasAllItsFilesBesideIt()
    {
        PlayerFiles player = game.Start().Player;

        Assert.Equal(PortableChange.Done, player.MakePortable());

        Assert.Equal(game.Files.Keys.Order(StringComparer.Ordinal), FindGameFiles());
        Assert.All(game.Files, file => Assert.Equal(file.Value, game.ReadGameFile(file.Key)));
        Assert.Equal([game.DataFolder], Directory.GetFileSystemEntries(game.ProgramFolder));
    }

    /// <summary>A player can also make an empty folder with the name data, without the page for settings.</summary>
    [Fact]
    public void AnEmptyFolderIsFilledAtTheStart()
    {
        Directory.CreateDirectory(game.DataFolder);

        Assert.True(game.Start().Player.IsPortable);

        Assert.Equal(game.Files.Keys.Order(StringComparer.Ordinal), FindGameFiles());
    }

    [Fact]
    public void AnUpdateRenewsEveryFileThatNobodyChanged()
    {
        game.StartPortable();
        Update();

        (GameData data, _) = game.Start();

        Assert.Equal("second version", game.ReadGameFile("notes.txt"));
        Assert.Equal("second version", ReadText(data, "notes.txt"));
        Assert.Equal(game.Files.Keys.Order(StringComparer.Ordinal), FindGameFiles());
        Assert.Empty(data.ChangeProblems);
    }

    [Fact]
    public void AnUpdateKeepsWhatThePlayerChanged()
    {
        game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");
        game.ChangeGameFile("art/wall.png", "my wall");
        game.ChangeGameFile("art/mine.png", "a picture of mine");
        Update();

        (GameData data, _) = game.Start();

        // The second version has no wall any more, but the player's one is not the game's to delete.
        Assert.Equal(("mine", "my wall"), (ReadText(data, "notes.txt"), game.ReadGameFile("art/wall.png")));
        Assert.Equal("a picture of mine", game.ReadGameFile("art/mine.png"));
        Assert.Equal("new", game.ReadGameFile("art/new.png"));

        // Two updates later it is still the player's.
        game.Files["notes.txt"] = "third version";
        Assert.Equal("mine", ReadText(game.Start().Data, "notes.txt"));
    }

    [Fact]
    public void AChangedFileThatIsDeletedComesBackAsTheOriginal()
    {
        game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");
        game.Start();
        File.Delete(Path.Combine(game.GameFolder, "notes.txt"));

        Assert.Equal("original", ReadText(game.Start().Data, "notes.txt"));
        Assert.Equal("original", game.ReadGameFile("notes.txt"));
    }

    /// <summary>A player who changes a file back wants the updates again.</summary>
    [Fact]
    public void AFileThatIsChangedBackIsRenewedAgain()
    {
        game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");
        game.Start();
        game.ChangeGameFile("notes.txt", "original");
        Update();

        Assert.Equal("second version", ReadText(game.Start().Data, "notes.txt"));
    }

    /// <summary>Without the list, nobody knows whether an older file was changed, so it stays. Losing a player's work would be worse.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nonsense\n\0\0")]
    public void WithoutTheListNothingIsReplaced(string? record)
    {
        game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");

        if (record is null)
        {
            File.Delete(game.RecordPath);
        }
        else
        {
            File.WriteAllText(game.RecordPath, record);
        }

        Assert.Equal("mine", ReadText(game.Start().Data, "notes.txt"));

        // The other files are the same as in the game, so they are in the list again and get the next update.
        game.Files[LevelName] = LevelFile.Good.Replace("\"lives\": 3", "\"lives\": 4");
        Assert.Equal(4, game.Start().Data.Read(LevelName, LevelFile.Format).Lives);
        Assert.Equal("mine", game.ReadGameFile("notes.txt"));
    }

    /// <summary>An old file with a new game could be wrong in ways that nobody has tested.</summary>
    [Fact]
    public void AFileThatCannotBeRenewedDoesNotCount()
    {
        game.StartPortable();
        Update();

        using (new FileStream(Path.Combine(game.GameFolder, "notes.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            (GameData data, _) = game.Start();

            Assert.Equal("second version", ReadText(data, "notes.txt"));
            Assert.StartsWith("data/game: Some files could not be brought up to date", Assert.Single(data.ChangeProblems));
        }

        Assert.Equal("second version", ReadText(game.Start().Data, "notes.txt"));
        Assert.Equal("second version", game.ReadGameFile("notes.txt"));
    }

    [Fact]
    public void NothingIsWrittenWhenNothingIsNew()
    {
        game.StartPortable();
        string[] files = Directory.GetFiles(game.DataFolder, "*", SearchOption.AllDirectories);
        DateTime longAgo = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Array.ForEach(files, file => File.SetLastWriteTimeUtc(file, longAgo));

        game.Start();

        Assert.All(files, file => Assert.Equal(longAgo, File.GetLastWriteTimeUtc(file)));
    }

    [Fact]
    public void ADataFolderFromAnOlderVersionGetsTheFilesToo()
    {
        (GameData data, _) = game.StartPortable();
        Directory.Delete(game.GameFolder, recursive: true);
        File.Delete(game.RecordPath);
        data.Dispose();

        game.Start();

        Assert.Equal(game.Files.Keys.Order(StringComparer.Ordinal), FindGameFiles());
    }

    /// <summary>Somebody deleted the saves but kept the changes, and then chose the line on the page.</summary>
    [Fact]
    public void ChangesThatAreThereAlreadySurviveMakingTheGamePortable()
    {
        game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");
        PlayerFiles player = PlayerFiles.InFoldersBeforeStart(game.OwnFolder, game.ProgramFolder, game.OpenData());

        Assert.Equal(PortableChange.Done, player.MakePortable());

        Assert.Equal("mine", game.ReadGameFile("notes.txt"));
        Assert.Equal("mine", ReadText(game.Start().Data, "notes.txt"));
        Assert.Equal([game.DataFolder], Directory.GetFileSystemEntries(game.ProgramFolder));
    }

    /// <summary>The game's second version changed a file, has a new one, and lost one.</summary>
    private void Update()
    {
        game.Files["notes.txt"] = "second version";
        game.Files["art/new.png"] = "new";
        game.Files.Remove("art/wall.png");
    }

    private IEnumerable<string> FindGameFiles()
    {
        return Directory.GetFiles(game.GameFolder, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(game.GameFolder, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
    }

    private static string ReadText(GameData data, string name)
    {
        return Encoding.UTF8.GetString(data.ReadBytes(name));
    }
}
