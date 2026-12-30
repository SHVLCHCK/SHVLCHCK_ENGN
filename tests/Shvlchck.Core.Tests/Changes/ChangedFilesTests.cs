// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Core.Changes;
using Shvlchck.Core.Tests.Data;

namespace Shvlchck.Core.Tests.Changes;

/// <summary>Which file counts when a player changed some, and what a mistake in one of them does.</summary>
public sealed class ChangedFilesTests : IDisposable
{
    private const string LevelName = PortableTestGame.LevelName;

    private readonly PortableTestGame game = new();

    public void Dispose()
    {
        game.Dispose();
    }

    /// <summary>First mods, then data/game, then the files inside the game.</summary>
    [Theory]
    [InlineData(false, false, "original")]
    [InlineData(false, true, "portable")]
    [InlineData(true, false, "mod")]
    [InlineData(true, true, "mod")]
    public void TheFirstPlaceWithTheFileCounts(bool isInMods, bool isInData, string expected)
    {
        game.StartPortable();

        if (isInMods)
        {
            game.WriteMod("notes.txt", "mod");
        }

        if (isInData)
        {
            game.ChangeGameFile("notes.txt", "portable");
        }

        (GameData data, _) = game.Start();

        Assert.Equal(expected, ReadText(data, "notes.txt"));
        Assert.Equal("a wall", ReadText(data, "art/wall.png"));
        Assert.Empty(data.ChangeProblems);
    }

    [Fact]
    public void AGameThatIsNotPortableUsesModsAndMakesNoFolder()
    {
        game.WriteMod("notes.txt", "mod");

        (GameData data, PlayerFiles player) = game.Start();

        Assert.Equal("mod", ReadText(data, "notes.txt"));
        Assert.False(player.IsPortable);
        Assert.Equal([game.ModsFolder], Directory.GetFileSystemEntries(game.ProgramFolder));
        Assert.False(Directory.Exists(game.OwnFolder));
    }

    [Fact]
    public void AGameThatWasNotExportedWithPermissionHasNoMods()
    {
        game.WriteMod("notes.txt", "mod");
        GameData data = game.OpenData();
        GameFile own = data.ReadGameFile() with { CanBePortable = null };
        PlayerFiles player = PlayerFiles.ForExportedGame(own, new(game.ProgramFolder, PortableObstacle.None), data);

        player.LookBesideGame();
        player.UseChangedGameFiles();

        Assert.Equal("original", ReadText(data, "notes.txt"));
    }

    /// <summary>Such a folder is no good for saves, but reading a file there harms nothing.</summary>
    [Theory]
    [InlineData(PortableObstacle.HiddenPlace)]
    [InlineData(PortableObstacle.TemporaryPlace)]
    public void ModsCountWhereAGameCannotBePortable(PortableObstacle obstacle)
    {
        game.WriteMod("notes.txt", "mod");
        GameData data = game.OpenData();
        PlayerFiles player = PlayerFiles.ForExportedGame(data.ReadGameFile(), new(game.ProgramFolder, obstacle), data);

        player.LookBesideGame();
        player.UseChangedGameFiles();

        Assert.False(player.IsPortable);
        Assert.Equal("mod", ReadText(data, "notes.txt"));
    }

    /// <summary>The message has the file as the player knows it, and the line.</summary>
    [Fact]
    public void AMistakeGivesTheOriginalAndAMessageWithTheLine()
    {
        game.WriteMod(LevelName, LevelFile.Good.Replace("\"lives\": 3", "\"lives\": 99"));

        (GameData data, _) = game.Start();
        LevelFile level = data.Read(LevelName, LevelFile.Format);

        Assert.Equal(3, level.Lives);
        string problem = Assert.Single(data.ChangeProblems);
        Assert.StartsWith($"mods/{LevelName}", problem);
        Assert.Contains("line 7", problem);
        Assert.DoesNotContain("SHV", problem);

        // It is told only once, however often the game reads the file.
        Assert.Equal(3, data.Read(LevelName, LevelFile.Format).Lives);
        Assert.Single(data.ChangeProblems);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"formatVersion\": 2, ")]
    [InlineData("\0\0\0\0")]
    [InlineData("{ \"formatVersion\": 77 }")]
    public void ADamagedFileGivesTheOriginal(string contents)
    {
        game.WriteMod(LevelName, contents);

        (GameData data, _) = game.Start();

        Assert.Equal(3, data.Read(LevelName, LevelFile.Format).Lives);
        Assert.Contains($"mods/{LevelName}", Assert.Single(data.ChangeProblems));
    }

    /// <summary>With a mistake in both, the next place counts each time, and the player hears about both.</summary>
    [Fact]
    public void AMistakeInModsGivesTheFileInDataWhenThatOneIsRight()
    {
        game.StartPortable();
        game.WriteMod(LevelName, "{");
        game.ChangeGameFile(LevelName, LevelFile.Good.Replace("\"lives\": 3", "\"lives\": 5"));

        (GameData data, _) = game.Start();
        Assert.Equal(5, data.Read(LevelName, LevelFile.Format).Lives);

        game.ChangeGameFile(LevelName, "}");
        (data, _) = game.Start();
        Assert.Equal(3, data.Read(LevelName, LevelFile.Format).Lives);
        Assert.Collection(
            data.ChangeProblems,
            problem => Assert.StartsWith($"mods/{LevelName}", problem),
            problem => Assert.StartsWith($"data/game/{LevelName}", problem));
    }

    [Fact]
    public void AFileThatAnotherProgramHoldsGivesTheOriginal()
    {
        game.WriteMod("notes.txt", "mod");
        (GameData data, _) = game.Start();

        using (new FileStream(Path.Combine(game.ModsFolder, "notes.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal("original", ReadText(data, "notes.txt"));
        }

        Assert.StartsWith("mods/notes.txt: The file cannot be read.", Assert.Single(data.ChangeProblems));
    }

    [Fact]
    public void ANewFileCanBeNamedByAChangedOne()
    {
        game.WriteMod("art/new.png", "a new wall");
        game.WriteMod(LevelName, LevelFile.Good.Replace("art/wall.png", "art/new.png"));

        (GameData data, _) = game.Start();

        Assert.Equal("art/new.png", data.Read(LevelName, LevelFile.Format).Picture);
        Assert.Equal("a new wall", ReadText(data, "art/new.png"));
        Assert.Contains("art/new.png", data.FileNames);
        Assert.Empty(data.ChangeProblems);
    }

    [Fact]
    public void AChangedFileThatNamesAMissingOneGivesTheOriginal()
    {
        game.WriteMod(LevelName, LevelFile.Good.Replace("art/wall.png", "art/new.png"));

        (GameData data, _) = game.Start();

        Assert.Equal("art/wall.png", data.Read(LevelName, LevelFile.Format).Picture);
        Assert.Contains("art/new.png", Assert.Single(data.ChangeProblems));
    }

    /// <summary>Notes and pictures of a mod's author change nothing and need no message.</summary>
    [Fact]
    public void AFileThatTheGameDoesNotKnowIsIgnored()
    {
        game.WriteMod("README.md", "My mod");
        game.WriteMod("Pictures of me/me.PNG", "me");

        (GameData data, _) = game.Start();

        Assert.Equal(game.Files.Keys.Order(StringComparer.Ordinal), data.FileNames);
        Assert.Empty(data.ChangeProblems);
    }

    [Fact]
    public void AFileWithASlightlyWrongNameIsExplained()
    {
        game.WriteMod("Notes.TXT", "mod");

        (GameData data, _) = game.Start();

        Assert.Equal("original", ReadText(data, "notes.txt"));
        Assert.Equal("mods/Notes.TXT: The name must be exactly 'notes.txt'. Rename the file.", Assert.Single(data.ChangeProblems));
    }

    [Theory]
    [InlineData("\"id\": \"test-game\"", "\"id\": \"other-game\"", "'id' must stay")]
    [InlineData("\"publisher\": \"Shovelchick\"", "\"publisher\": \"Me\"", "'publisher' must stay")]
    public void AChangedGameFileCannotTakeTheSavesAway(string old, string changed, string expected)
    {
        game.WriteMod("game.json", game.Files["game.json"].Replace(old, changed));

        (GameData data, _) = game.Start();

        Assert.Equal(("test-game", "Shovelchick"), (data.ReadGameFile().Id, data.ReadGameFile().Publisher));
        string problem = Assert.Single(data.ChangeProblems);
        Assert.Contains(expected, problem);
        Assert.Contains("line", problem);
    }

    [Fact]
    public void OtherPartsOfTheGameFileCanChange()
    {
        game.WriteMod("game.json", game.Files["game.json"].Replace("\"width\": 40", "\"width\": 80"));

        Assert.Equal(80, game.Start().Data.ReadGameFile().Window.Width);
    }

    /// <summary>A game can find mistakes that no format knows, such as a level that nobody can win.</summary>
    [Fact]
    public void ACheckOfTheGameGivesTheOriginalToo()
    {
        game.WriteMod(LevelName, LevelFile.Good.Replace("\"lives\": 3", "\"lives\": 8"));
        (GameData data, _) = game.Start();

        LevelFile level = data.ReadChecked(() =>
        {
            LevelFile read = data.Read(LevelName, LevelFile.Format);
            return read.Lives > 5 ? throw new InvalidOperationException("Too many lives.") : read;
        });

        Assert.Equal(3, level.Lives);
        Assert.Equal($"mods/{LevelName}: Too many lives.", Assert.Single(data.ChangeProblems));
    }

    [Theory]
    [InlineData("mods/a/b.json", "a/b.json, line 3: Wrong.", "mods/a/b.json, line 3: Wrong.")]
    [InlineData("data/game/b.json", "b.json, line 3: Wrong.", "data/game/b.json, line 3: Wrong.")]
    [InlineData("mods/b.json", "The file 'mods/b.json' is wrong.", "The file 'mods/b.json' is wrong.")]
    [InlineData("mods/b.json", "Wrong.", "mods/b.json: Wrong.")]
    [InlineData("mods/a.json, mods/b.json", "Wrong.", "mods/a.json, mods/b.json: Wrong.")]
    public void TheNameOfTheFileIsInAMessageOnce(string files, string reason, string expected)
    {
        Assert.Equal(expected, new ChangeProblem(files, reason).ToString());
    }

    [Fact]
    public void AMistakeInTheGameItselfIsThrownAsAlways()
    {
        game.WriteMod("notes.txt", "mod");
        (GameData data, _) = game.Start();

        Assert.Throws<InvalidOperationException>(() => data.ReadChecked<string>(() =>
        {
            data.ReadBytes("notes.txt");
            throw new InvalidOperationException("The game's own mistake.");
        }));
        Assert.Equal("original", ReadText(data, "notes.txt"));
    }

    [Fact]
    public void OnlyTheFileThatAnErrorNamesIsPutAside()
    {
        game.WriteMod("notes.txt", "mod");
        game.WriteMod("art/wall.png", "another wall");
        (GameData data, _) = game.Start();
        data.ReadBytes("notes.txt");
        data.ReadBytes("art/wall.png");

        Assert.True(data.TryPutAsideChanges(new InvalidOperationException("mods/notes.txt is too short.")));
        Assert.Equal(("original", "another wall"), (ReadText(data, "notes.txt"), ReadText(data, "art/wall.png")));

        // This one names none, so everything that is left can be the reason.
        Assert.True(data.TryPutAsideChanges(new InvalidOperationException("Something went wrong.")));
        Assert.Equal("a wall", ReadText(data, "art/wall.png"));

        Assert.False(data.TryPutAsideChanges(new InvalidOperationException("Something went wrong.")));
        Assert.Equal(2, data.ChangeProblems.Count);
    }

    /// <summary>The copy of a file in data/game that nobody changed cannot be the reason of anything.</summary>
    [Fact]
    public void AnUnchangedFileIsNeverPutAside()
    {
        (GameData data, _) = game.StartPortable();
        data.ReadBytes("notes.txt");

        Assert.False(data.TryPutAsideChanges(new InvalidOperationException("notes.txt")));
    }

    [Fact]
    public void ALongListOfMistakesIsCutShort()
    {
        game.WriteMod(LevelName, """{ "formatVersion": 2, "a": 1, "b": 2, "c": 3, "d": 4, "e": 5, "f": 6 }""");

        (GameData data, _) = game.Start();
        data.Read(LevelName, LevelFile.Format);

        Assert.InRange(Assert.Single(data.ChangeProblems).Split('\n').Length, 2, 6);
    }

    [Fact]
    public void ATestCanUseAFolderWithChangedFiles()
    {
        game.WriteMod("notes.txt", "mod");
        GameData data = game.OpenData();

        data.UseChangedFiles(game.ModsFolder);

        Assert.Equal("mod", ReadText(data, "notes.txt"));
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => data.UseChangedFiles(game.GameFolder));
        Assert.Contains("Correct the path.", error.Message);
    }

    private static string ReadText(GameData data, string name)
    {
        return Encoding.UTF8.GetString(data.ReadBytes(name));
    }
}
