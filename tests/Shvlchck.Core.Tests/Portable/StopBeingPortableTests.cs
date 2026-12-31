// 261230_code
// 261230_documentation
using System.IO.Compression;
using System.Text;
using Shvlchck.Core.Tests.Changes;
using Shvlchck.Core.Tests.Data;

namespace Shvlchck.Core.Tests.Portable;

/// <summary>A portable game that stops: the saves go back, everything goes into an archive, and only then the folder goes.</summary>
public sealed class StopBeingPortableTests : IDisposable
{
    private const string SaveName = "saves/first.json";

    private readonly PortableTestGame game = new();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void EverythingIsInTheArchiveAndTheSavesAreBack()
    {
        (GameData data, PlayerFiles player) = game.StartPortable();
        Save(player, lives: 2);
        game.ChangeGameFile("notes.txt", "mine");
        WriteOther("my own/Übersicht.txt", "not of the game");
        File.SetAttributes(WriteOther(".hidden", "hidden"), FileAttributes.Hidden);
        Dictionary<string, string> before = ReadFolder(game.DataFolder);

        Assert.Equal(PortableChange.Done, player.StopBeingPortable(canReplaceFiles: false));

        Assert.Equal(game.ArchivePath, player.ArchivePath);
        Assert.Equal(before, ReadArchive(game.ArchivePath));
        Assert.Contains("my own/Übersicht.txt", before.Keys);
        Assert.Contains(".hidden", before.Keys);
        Assert.Equal([game.ArchivePath], Directory.GetFileSystemEntries(game.ProgramFolder));
        Assert.Equal(2, Load(player));
        Assert.False(player.IsPortable);
        Assert.Equal("original", Encoding.UTF8.GetString(data.ReadBytes("notes.txt")));
    }

    /// <summary>As if it was never made portable, except that mods goes on to count.</summary>
    [Fact]
    public void TheNextStartUsesTheFilesInside()
    {
        (_, PlayerFiles player) = game.StartPortable();
        game.ChangeGameFile("notes.txt", "mine");
        game.WriteMod("art/wall.png", "mod");
        player.StopBeingPortable(canReplaceFiles: false);

        (GameData data, PlayerFiles again) = game.Start();

        Assert.False(again.IsPortable);
        Assert.Equal("original", Encoding.UTF8.GetString(data.ReadBytes("notes.txt")));
        Assert.Equal("mod", Encoding.UTF8.GetString(data.ReadBytes("art/wall.png")));
    }

    [Fact]
    public void ASecondArchiveOfTheSameDayGetsANumber()
    {
        File.WriteAllText(game.ArchivePath, "another archive");
        PlayerFiles player = game.StartPortable().Player;

        Assert.Equal(PortableChange.Done, player.StopBeingPortable(canReplaceFiles: false));

        Assert.Equal("another archive", File.ReadAllText(game.ArchivePath));
        Assert.Equal(game.DataFolder + "-2026-12-30-2.zip", player.ArchivePath);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public void WhileTheDiskIsFullEverythingStays(int freeBytes)
    {
        AssertThatNothingChanges(path => new FullDisk(path, freeBytes));
    }

    /// <summary>The system says that all is well, and yet the archive on the disk is wrong.</summary>
    [Theory]
    [InlineData(0.1)]
    [InlineData(0.5)]
    [InlineData(0.99)]
    public void WhenTheArchiveIsDamagedEverythingStays(double place)
    {
        AssertThatNothingChanges(path => new DamagingFile(path, contents => contents[(int)(contents.Length * place)] ^= 0xFF));
    }

    [Fact]
    public void WhenTheArchiveIsCutShortEverythingStays()
    {
        AssertThatNothingChanges(path => new DamagingFile(path, contents => contents.SetLength(contents.Length / 2)));
    }

    [Theory]
    [InlineData("save/saves/first.json")]
    [InlineData("game/notes.txt")]
    public void WhileAnotherProgramHoldsAFileEverythingStays(string name)
    {
        PlayerFiles player = StartWithTwoSaves();

        using (new FileStream(Path.Combine(game.DataFolder, name), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(PortableChange.Failed, player.StopBeingPortable(canReplaceFiles: true));
        }

        AssertThatNothingChanged(player);

        // Once the file is free, it works.
        Assert.Equal(PortableChange.Done, player.StopBeingPortable(canReplaceFiles: true));
        Assert.Equal(1, Load(player));
    }

    /// <summary>Reading is allowed, so the archive is complete, but the folder cannot get another name.</summary>
    [Fact]
    public void WhenTheFolderCannotGoTheArchiveGoesAgain()
    {
        PlayerFiles player = StartWithTwoSaves();

        using (new FileStream(Path.Combine(game.GameFolder, "notes.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (player.StopBeingPortable(canReplaceFiles: true) == PortableChange.Done)
            {
                // Other systems than Windows rename a folder with open files, which is right too.
                Assert.False(OperatingSystem.IsWindows());
                return;
            }
        }

        AssertThatNothingChanged(player);
    }

    [Fact]
    public void APlayerWhoSaysNoKeepsEverything()
    {
        PlayerFiles player = StartWithTwoSaves();

        Assert.Equal(PortableChange.NeedsAnswer, player.StopBeingPortable(canReplaceFiles: false));

        AssertThatNothingChanged(player);
    }

    [Fact]
    public void AGameCanBePortableAgainAfterwards()
    {
        PlayerFiles player = game.StartPortable().Player;
        Save(player, lives: 2);
        player.StopBeingPortable(canReplaceFiles: false);

        Assert.Equal(PortableChange.Done, player.MakePortable());

        Assert.Equal(2, Load(game.Start().Player));
        Assert.Equal("original", game.ReadGameFile("notes.txt"));
        Assert.True(File.Exists(game.ArchivePath));
    }

    private void AssertThatNothingChanges(Func<string, Stream> createArchiveFile)
    {
        PlayerFiles player = StartWithTwoSaves(createArchiveFile);

        Assert.Equal(PortableChange.Failed, player.StopBeingPortable(canReplaceFiles: true));

        AssertThatNothingChanged(player);
    }

    /// <summary>The save in the player's own folder has 9 lives, and the one beside the game 1.</summary>
    private PlayerFiles StartWithTwoSaves(Func<string, Stream>? createArchiveFile = null)
    {
        Save(PlayerFiles.InFolder(game.OwnFolder), lives: 9);
        PlayerFiles player = game.StartPortable(createArchiveFile).Player;
        Save(player, lives: 1);
        return player;
    }

    private void AssertThatNothingChanged(PlayerFiles player)
    {
        Assert.True(player.IsPortable);
        Assert.Null(player.ArchivePath);
        Assert.Equal((1, 9), (Load(player), Load(PlayerFiles.InFolder(game.OwnFolder))));
        Assert.Equal("original", game.ReadGameFile("notes.txt"));
        Assert.Equal([game.DataFolder], Directory.GetFileSystemEntries(game.ProgramFolder));
        Assert.Equal([game.OwnFolder], Directory.GetDirectories(Path.GetDirectoryName(game.OwnFolder)!, "own*"));
        Assert.True(game.Start().Player.IsPortable);
    }

    private string WriteOther(string name, string contents)
    {
        string path = Path.Combine(game.DataFolder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    private static void Save(PlayerFiles files, int lives)
    {
        files.Write(SaveName, LevelFile.Format.Read(Encoding.UTF8.GetBytes(LevelFile.Good), "a save", otherFiles: null, "TEST") with { Lives = lives }, LevelFile.Format);
    }

    private static int? Load(PlayerFiles files)
    {
        return files.Read(SaveName, LevelFile.Format)?.Lives;
    }

    private static Dictionary<string, string> ReadFolder(string folder)
    {
        return Directory.GetFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.None })
            .Order(StringComparer.Ordinal)
            .ToDictionary(path => Path.GetRelativePath(folder, path).Replace('\\', '/'), File.ReadAllText);
    }

    private static Dictionary<string, string> ReadArchive(string path)
    {
        using ZipArchive archive = ZipFile.OpenRead(path);
        return archive.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using StreamReader reader = new(entry.Open());
            return reader.ReadToEnd();
        });
    }

    /// <summary>Takes only so many bytes, as a disk does that is almost full.</summary>
    private sealed class FullDisk(string path, int freeBytes) : FileStream(path, FileMode.Create)
    {
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (Position + count > freeBytes)
            {
                throw new IOException("There is not enough space on the disk.");
            }

            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            byte[] bytes = buffer.ToArray();
            Write(bytes, 0, bytes.Length);
        }

        public override void WriteByte(byte value)
        {
            Write([value], 0, 1);
        }
    }

    /// <summary>Changes the finished file just before it is closed.</summary>
    private sealed class DamagingFile(string path, Action<DamagedContents> damage) : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing && CanRead)
            {
                DamagedContents contents = new(ToArray());
                damage(contents);
                File.WriteAllBytes(path, contents.ToArray());
            }

            base.Dispose(disposing);
        }
    }

    private sealed class DamagedContents(byte[] contents)
    {
        private byte[] contents = contents;

        public int Length => contents.Length;

        public byte this[int index]
        {
            get => contents[index];
            set => contents[index] = value;
        }

        public void SetLength(int length)
        {
            contents = contents[..length];
        }

        public byte[] ToArray()
        {
            return contents;
        }
    }
}
