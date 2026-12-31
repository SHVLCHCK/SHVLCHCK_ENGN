// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core.Portable;
using Shvlchck.Core.Tests.Data;

namespace Shvlchck.Core.Tests.Portable;

/// <summary>Makes games portable with real folders on the disk. None of them is the folder of a real player.</summary>
public sealed class PortableFilesTests : IDisposable
{
    private const string SaveName = "saves/first.json";
    private const string SettingsName = "settings.json";

    private static readonly LevelFile FirstSave = new()
    {
        Name = "First",
        IsSecret = false,
        BallSpeed = 7.5f,
        Lives = 3,
        Mood = Mood.Tense,
        Picture = "art/wall.png",
        Background = Color.Black,
        Bricks = [],
        Scores = new Dictionary<string, int>(),
    };

    private readonly TemporaryFolder folder = new();

    public PortableFilesTests()
    {
        Directory.CreateDirectory(ProgramFolder);
    }

    /// <summary>Players have names like this, and their folders too.</summary>
    private string OwnFolder => folder.PathTo("Jörg Weiß", "Shovelchick", "test-game");

    private string ProgramFolder => folder.PathTo("Spiele für Änne", "Star");

    private string DataFolder => Path.Combine(ProgramFolder, "data");

    private string PortableSave => Path.Combine(DataFolder, "save", "saves", "first.json");

    private string PortableSettings => Path.Combine(DataFolder, "config", "settings.json");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("settings.json", true)]
    [InlineData("controls.json", true)]
    [InlineData("preferences.json", true)]
    [InlineData("settings/sound.json", true)]
    [InlineData("settings.json.unreadable", true)]
    [InlineData("settings.json.unreadable-2", true)]
    [InlineData("saves/first.json", false)]
    [InlineData("saves/settings.json", false)]
    [InlineData("progress.json", false)]
    [InlineData("progress.json.unreadable", false)]
    public void TheNameOfAFileDecidesWhereItBelongs(string name, bool isSetting)
    {
        Assert.Equal(isSetting, PlayerFileSorting.IsSetting(name));
    }

    [Fact]
    public void WithoutTheFolderEverythingStaysInThePlayersOwnFolder()
    {
        PlayerFiles files = Open();
        Write(files, SaveName, lives: 2);

        Assert.False(files.IsPortable);
        Assert.Equal(OwnFolder, files.Folder);
        Assert.True(File.Exists(Path.Combine(OwnFolder, "saves", "first.json")));
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void WithTheFolderSavesAndSettingsAreBesideTheGame()
    {
        Directory.CreateDirectory(DataFolder);

        PlayerFiles files = Open();
        Assert.True(Directory.Exists(Path.Combine(DataFolder, "save")));
        Assert.True(Directory.Exists(Path.Combine(DataFolder, "config")));
        Write(files, SaveName, lives: 2);
        Write(files, SettingsName, lives: 4);

        Assert.True(files.IsPortable);
        Assert.Equal(DataFolder, files.Folder);
        Assert.True(File.Exists(PortableSave));
        Assert.True(File.Exists(PortableSettings));
        Assert.Equal((2, 4), (Read(files, SaveName), Read(files, SettingsName)));
        Assert.False(Directory.Exists(OwnFolder));
    }

    [Fact]
    public void AMovedGameStillHasItsSaves()
    {
        WriteOwnFiles();
        Assert.Equal(PortableChange.Done, Open().MakePortable());
        string otherProgramFolder = folder.PathTo("USB", "Star");
        Directory.CreateDirectory(Path.GetDirectoryName(otherProgramFolder)!);
        Directory.Move(ProgramFolder, otherProgramFolder);

        PlayerFiles moved = PlayerFiles.InFolders(folder.PathTo("other player"), otherProgramFolder);

        Assert.True(moved.IsPortable);
        Assert.Equal((3, 5), (Read(moved, SaveName), Read(moved, SettingsName)));
    }

    [Fact]
    public void MakingAGamePortableCopiesEverythingAndDeletesNothing()
    {
        WriteOwnFiles();
        File.WriteAllText(Path.Combine(OwnFolder, "settings.json.unreadable"), "an old one");
        File.WriteAllText(Path.Combine(OwnFolder, "settings.json~unfinished"), "half of o");
        PlayerFiles files = Open();
        Assert.Equal(PortableObstacle.None, files.FindPortableObstacle());

        Assert.Equal(PortableChange.Done, files.MakePortable());

        Assert.True(files.IsPortable);
        Assert.Equal((3, 5), (Read(files, SaveName), Read(files, SettingsName)));
        Assert.Equal(4, Directory.GetFiles(OwnFolder, "*", SearchOption.AllDirectories).Length);
        Assert.Equal("an old one", File.ReadAllText(PortableSettings + ".unreadable"));
        Assert.False(File.Exists(PortableSettings + "~unfinished"));
        Assert.Equal([DataFolder], Directory.GetFileSystemEntries(ProgramFolder));

        Write(files, SaveName, lives: 1);
        Assert.Equal((1, 3), (Read(files, SaveName), Read(PlayerFiles.InFolder(OwnFolder), SaveName)));
        Assert.True(Open().IsPortable);
    }

    [Fact]
    public void AGameWithoutAnyFilesCanBecomePortableToo()
    {
        PlayerFiles files = Open();

        Assert.Equal(PortableChange.Done, files.MakePortable());
        Write(files, SaveName, lives: 2);

        Assert.True(File.Exists(PortableSave));
    }

    [Fact]
    public void WhatThePlayerPutIntoTheFolderStaysThere()
    {
        WriteOwnFiles();
        PlayerFiles files = PlayerFiles.InFolders(OwnFolder, ProgramFolder);
        Directory.CreateDirectory(Path.Combine(DataFolder, "pictures"));
        File.WriteAllText(Path.Combine(DataFolder, "pictures", "me.txt"), "hello");

        Assert.Equal(PortableChange.Done, files.MakePortable());

        Assert.Equal("hello", File.ReadAllText(Path.Combine(DataFolder, "pictures", "me.txt")));
        Assert.Equal([DataFolder], Directory.GetFileSystemEntries(ProgramFolder));
        Assert.Equal(3, Read(files, SaveName));
    }

    /// <summary>A file that another program holds open cannot be copied, which stops the copy in the middle.</summary>
    [Fact]
    public void AnInterruptedCopyLeavesTheGameWithItsOldFiles()
    {
        WriteOwnFiles();
        PlayerFiles files = Open();

        using (LockOwnFile("settings.json"))
        {
            Assert.Equal(PortableChange.Failed, files.MakePortable());
        }

        Assert.False(files.IsPortable);
        Assert.False(Directory.Exists(DataFolder));
        Assert.Equal((3, 5), (Read(files, SaveName), Read(files, SettingsName)));

        // What is left of the first copy is in the way of nothing.
        Assert.False(Open().IsPortable);
        Assert.Equal(PortableChange.Done, files.MakePortable());
        Assert.Equal((3, 5), (Read(files, SaveName), Read(files, SettingsName)));
    }

    /// <summary>The computer can be turned off at any moment, also when the copies are complete but not in their place.</summary>
    [Fact]
    public void ACopyThatNeverTookItsPlaceDoesNotCount()
    {
        WriteOwnFiles();
        Directory.CreateDirectory(DataFolder + ".copying/save/saves");
        File.WriteAllText(DataFolder + ".copying/save/saves/first.json", "{ half");
        Directory.CreateDirectory(DataFolder + ".before");

        PlayerFiles files = Open();

        Assert.False(files.IsPortable);
        Assert.Equal(3, Read(files, SaveName));
    }

    [Fact]
    public void TheFolderBesideTheGameWinsWhenBothHaveSaves()
    {
        WriteOwnFiles();
        Open().MakePortable();
        Write(Open(), SaveName, lives: 1);
        Write(PlayerFiles.InFolder(OwnFolder), SaveName, lives: 9);

        PlayerFiles files = OpenAsExported(out PortableStart start);

        Assert.Equal(PortableStart.Portable, start);
        Assert.Equal(1, Read(files, SaveName));
        Assert.Equal(9, Read(PlayerFiles.InFolder(OwnFolder), SaveName));
    }

    [Fact]
    public void AnEmptyFolderBesideAGameWithSavesNeedsAQuestion()
    {
        WriteOwnFiles();
        Directory.CreateDirectory(DataFolder);

        PlayerFiles files = OpenAsExported(out PortableStart start);
        Assert.Equal(PortableStart.CanCopy, start);
        Assert.False(files.IsPortable);

        Assert.Equal(PortableChange.Done, files.MakePortable());
        Assert.Equal(3, Read(files, SaveName));
    }

    [Fact]
    public void APlayerCanStartAnewInTheFolder()
    {
        WriteOwnFiles();
        Directory.CreateDirectory(DataFolder);
        PlayerFiles files = OpenAsExported(out _);

        files.UseFolderBesideGame();

        Assert.True(files.IsPortable);
        Assert.Null(files.Read(SaveName, LevelFile.Format));
    }

    /// <summary>A file with the name of a folder makes writing impossible on every system, also for an administrator.</summary>
    [Fact]
    public void AFolderThatCannotBeWrittenLeavesThePlayersOwnFolder()
    {
        WriteOwnFiles();
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(Path.Combine(DataFolder, "save"), "");

        PlayerFiles files = OpenAsExported(out PortableStart start);

        Assert.Equal(PortableStart.CannotWrite, start);
        Assert.False(files.IsPortable);
        Assert.Equal(3, Read(files, SaveName));
    }

    [Fact]
    public void AProgramFolderThatCannotBeWrittenIsAnObstacle()
    {
        // The name of the file that tries it is taken by a folder.
        Directory.CreateDirectory(Path.Combine(ProgramFolder, "write-test"));
        PlayerFiles files = Open();

        Assert.Equal(PortableObstacle.CannotWrite, files.FindPortableObstacle());
        Assert.Equal(PortableChange.Failed, files.MakePortable());
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void AFolderWithFilesThatAppearedMeanwhileIsNotReplaced()
    {
        PlayerFiles files = Open();
        Directory.CreateDirectory(Path.GetDirectoryName(PortableSave)!);
        File.WriteAllText(PortableSave, "from another computer");

        Assert.Equal(PortableObstacle.HasFilesAlready, files.FindPortableObstacle());
        Assert.Equal(PortableChange.Failed, files.MakePortable());
        Assert.Equal("from another computer", File.ReadAllText(PortableSave));
    }

    [Fact]
    public void TwoGamesInTheSameFolderDoNotShareTheirSaves()
    {
        Assert.Equal(PortableChange.Done, Open().MakePortable());
        PlayerFiles otherGame = PlayerFiles.ForExportedGame(
            CreateGame(canBePortable: true) with { Id = "other-game" }, new ProgramPlace(ProgramFolder, PortableObstacle.None));

        Assert.Equal(PortableStart.NotPortable, otherGame.LookBesideGame());
        Assert.Equal(PortableObstacle.OtherGame, otherGame.FindPortableObstacle());
        Assert.Equal(PortableChange.Failed, otherGame.MakePortable());
    }

    [Fact]
    public void AGameThatStopsBeingPortableTakesItsFilesBack()
    {
        PlayerFiles files = Open();
        files.MakePortable();
        Write(files, SaveName, lives: 2);

        Assert.Equal(PortableChange.Done, files.StopBeingPortable(canReplaceFiles: false));

        Assert.False(files.IsPortable);
        Assert.Equal(2, Read(files, SaveName));
        Assert.Equal(OwnFolder, files.Folder);
        Assert.Equal([files.ArchivePath!], Directory.GetFileSystemEntries(ProgramFolder));
        Assert.Matches(@"data-\d{4}-\d\d-\d\d\.zip$", files.ArchivePath);
        Assert.False(Directory.Exists(OwnFolder + ".copying"));
        Assert.False(Open().IsPortable);
    }

    [Fact]
    public void OtherFilesOfThePlayerAreOnlyReplacedAfterAQuestion()
    {
        WriteOwnFiles();
        PlayerFiles files = Open();
        files.MakePortable();
        Write(files, SaveName, lives: 1);

        Assert.Equal(PortableChange.NeedsAnswer, files.StopBeingPortable(canReplaceFiles: false));
        Assert.True(files.IsPortable);
        Assert.Equal(3, Read(PlayerFiles.InFolder(OwnFolder), SaveName));

        Assert.Equal(PortableChange.Done, files.StopBeingPortable(canReplaceFiles: true));
        Assert.Equal((1, 5), (Read(files, SaveName), Read(files, SettingsName)));
    }

    [Fact]
    public void GoingBackThatFailsLeavesTheGamePortable()
    {
        PlayerFiles files = Open();
        files.MakePortable();
        Write(files, SaveName, lives: 1);

        // A folder with the name of the save is in the way.
        Directory.CreateDirectory(Path.Combine(OwnFolder, "saves", "first.json"));

        Assert.Equal(PortableChange.Failed, files.StopBeingPortable(canReplaceFiles: true));
        Assert.True(files.IsPortable);
        Assert.Equal(1, Read(files, SaveName));
        Assert.True(Open().IsPortable);
    }

    /// <summary>A folder with the name that the copies would like may be anybody's.</summary>
    [Fact]
    public void FoldersWithTheNamesForCopiesAreLeftAlone()
    {
        WriteOwnFiles();
        string besideGame = Path.Combine(DataFolder + ".copying", "notes.txt");
        string besideOwn = Path.Combine(OwnFolder + ".copying", "notes.txt");
        string oldBesideOwn = Path.Combine(OwnFolder + ".before", "notes.txt");

        foreach (string note in new[] { besideGame, besideOwn, oldBesideOwn })
        {
            Directory.CreateDirectory(Path.GetDirectoryName(note)!);
            File.WriteAllText(note, "keep");
        }

        PlayerFiles files = Open();
        Assert.Equal(PortableChange.Done, files.MakePortable());
        Write(files, SaveName, lives: 1);
        Assert.Equal(PortableChange.Done, files.StopBeingPortable(canReplaceFiles: true));

        Assert.All([besideGame, besideOwn, oldBesideOwn], note => Assert.Equal("keep", File.ReadAllText(note)));
        Assert.False(Directory.Exists(DataFolder + ".copying-2"));
        Assert.False(Directory.Exists(OwnFolder + ".copying-2"));
        Assert.False(Directory.Exists(OwnFolder + ".before-2"));
        Assert.Equal(1, Read(files, SaveName));
    }

    /// <summary>The last file cannot take its place, after others already did.</summary>
    [Fact]
    public void GoingBackThatFailsHalfwayChangesNothingInTheOwnFolder()
    {
        WriteOwnFiles();
        PlayerFiles files = Open();
        files.MakePortable();
        Write(files, SaveName, lives: 1);
        Write(files, SettingsName, lives: 2);
        Write(files, "saves/new.json", lives: 4);
        Write(files, "saves/zz.json", lives: 6);
        Directory.CreateDirectory(Path.Combine(OwnFolder, "saves", "zz.json"));

        Assert.Equal(PortableChange.Failed, files.StopBeingPortable(canReplaceFiles: true));

        PlayerFiles own = PlayerFiles.InFolder(OwnFolder);
        Assert.Equal((3, 5), (Read(own, SaveName), Read(own, SettingsName)));
        Assert.False(File.Exists(Path.Combine(OwnFolder, "saves", "new.json")));
        Assert.False(Directory.Exists(OwnFolder + ".before"));
        Assert.False(Directory.Exists(OwnFolder + ".copying"));
        Assert.True(files.IsPortable);
        Assert.Equal((1, 2), (Read(files, SaveName), Read(files, SettingsName)));
    }

    /// <summary>A game may choose such a name, so it must not be taken for what is left of a write.</summary>
    [Fact]
    public void AFileWhoseNameEndsInUnfinishedTravelsWithTheGame()
    {
        const string Name = "slot.unfinished";
        PlayerFiles files = Open();
        Write(files, "slot", lives: 2);
        Write(files, Name, lives: 3);
        Write(files, "slot", lives: 4);

        Assert.Equal(PortableChange.Done, files.MakePortable());

        Assert.Equal((4, 3), (Read(files, "slot"), Read(files, Name)));
    }

    [Fact]
    public void AGameCanChangeItsMindOften()
    {
        PlayerFiles files = Open();

        for (int lives = 1; lives <= 3; lives++)
        {
            Assert.Equal(PortableChange.Done, files.MakePortable());
            Write(files, SaveName, lives);
            Assert.Equal(PortableChange.Done, files.StopBeingPortable(canReplaceFiles: true));
            Assert.Equal(lives, Read(files, SaveName));
        }
    }

    [Fact]
    public void AGameThatDoesNotAllowItIsNeverPortable()
    {
        Directory.CreateDirectory(DataFolder);
        PlayerFiles files = PlayerFiles.ForExportedGame(
            CreateGame(canBePortable: null), new ProgramPlace(ProgramFolder, PortableObstacle.None));

        Assert.Equal(PortableStart.NotPortable, files.LookBesideGame());
        Assert.Equal(PortableObstacle.NotAllowed, files.FindPortableObstacle());
        Assert.Empty(Directory.GetFileSystemEntries(DataFolder));
    }

    [Theory]
    [InlineData(PortableObstacle.HiddenPlace)]
    [InlineData(PortableObstacle.TemporaryPlace)]
    public void ABadPlaceIsNeverUsed(PortableObstacle obstacle)
    {
        Directory.CreateDirectory(DataFolder);
        PlayerFiles files = PlayerFiles.ForExportedGame(CreateGame(canBePortable: true), new ProgramPlace(ProgramFolder, obstacle));

        Assert.Equal(PortableStart.NotPortable, files.LookBesideGame());
        Assert.Equal(obstacle, files.FindPortableObstacle());
        Assert.Equal(PortableChange.Failed, files.MakePortable());
    }

    [Fact]
    public void FilesInMemoryAreNeverPortable()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        Assert.Equal(PortableObstacle.NotExported, files.FindPortableObstacle());
        Assert.Equal(PortableChange.Failed, files.MakePortable());
        Assert.Equal("", files.Folder);
    }

    private PlayerFiles Open()
    {
        return PlayerFiles.InFolders(OwnFolder, ProgramFolder);
    }

    private PlayerFiles OpenAsExported(out PortableStart start)
    {
        // The folder was made by the helper for tests, so the game has the name that the helper uses. The player's own folder is named
        // after the publisher and the game, which a test must not touch.
        PlayerFiles files = PlayerFiles.InFoldersBeforeStart(OwnFolder, ProgramFolder);
        start = files.LookBesideGame();
        return files;
    }

    private void WriteOwnFiles()
    {
        PlayerFiles own = PlayerFiles.InFolder(OwnFolder);
        Write(own, SaveName, lives: 3);
        Write(own, SettingsName, lives: 5);
    }

    private FileStream LockOwnFile(string name)
    {
        return new FileStream(Path.Combine(OwnFolder, name), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    private static int? Read(PlayerFiles files, string name)
    {
        return files.Read(name, LevelFile.Format)?.Lives;
    }

    private static void Write(PlayerFiles files, string name, int lives)
    {
        files.Write(name, FirstSave with { Lives = lives }, LevelFile.Format);
    }

    private static GameFile CreateGame(bool? canBePortable)
    {
        return new GameFile
        {
            Id = "test-game",
            Title = "Test",
            Publisher = "Shovelchick",
            Version = "0.1.0",
            CanBePortable = canBePortable,
            Window = new WindowSize { Width = 1, Height = 1 },
            StepsPerSecond = 60,
        };
    }
}
