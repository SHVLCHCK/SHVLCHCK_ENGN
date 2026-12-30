// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Cli.Tests;
using Shvlchck.Core.Data;
using Shvlchck.Core.Portable;
using Shvlchck.Core.Tests.Data;

namespace Shvlchck.Core.Tests.Changes;

/// <summary>An exported game that can be portable, with folders of the test only. Nothing is ever in the folder of a real player.</summary>
internal sealed class PortableTestGame : IDisposable
{
    public const string LevelName = "levels/first.json";

    public static readonly DateOnly Today = new(2026, 12, 30);

    private readonly TemporaryFolder folder = new();
    private readonly List<GameData> opened = [];

    private int packCount;

    public PortableTestGame()
    {
        Directory.CreateDirectory(ProgramFolder);
    }

    /// <summary>The game's own files. Change them for another version of the game.</summary>
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal)
    {
        ["game.json"] = """
            {
              "formatVersion": 1,
              "id": "test-game",
              "title": "Test",
              "publisher": "Shovelchick",
              "version": "0.1.0",
              "canBePortable": true,
              "window": { "width": 40, "height": 20 },
              "stepsPerSecond": 30
            }
            """,
        ["art/wall.png"] = "a wall",
        [LevelName] = LevelFile.Good,
        ["notes.txt"] = "original",
    };

    public string OwnFolder => folder.PathTo("own");

    /// <summary>Players have folders like this one.</summary>
    public string ProgramFolder => folder.PathTo("Spiele für Änne");

    public string ModsFolder => Path.Combine(ProgramFolder, "mods");

    public string DataFolder => Path.Combine(ProgramFolder, "data");

    public string GameFolder => Path.Combine(DataFolder, "game");

    public string RecordPath => Path.Combine(DataFolder, "game-files.txt");

    public string ArchivePath => DataFolder + "-2026-12-30.zip";

    /// <summary>Starts the game as an exported one does, until it could read its first file.</summary>
    /// <param name="createArchiveFile">Creates the file for the archive, or null for a real one.</param>
    public (GameData Data, PlayerFiles Player) Start(Func<string, Stream>? createArchiveFile = null)
    {
        GameData data = OpenData();
        PlayerFiles player = CreatePlayerFiles(data, createArchiveFile);

        if (player.LookBesideGame() == PortableStart.CanCopy)
        {
            player.UseFolderBesideGame();
        }

        player.UseChangedGameFiles();
        return (data, player);
    }

    /// <summary>Starts the game, makes it portable, and starts it again.</summary>
    public (GameData Data, PlayerFiles Player) StartPortable(Func<string, Stream>? createArchiveFile = null)
    {
        Assert.Equal(PortableChange.Done, Start().Player.MakePortable());
        return Start(createArchiveFile);
    }

    public GameData OpenData()
    {
        string path = folder.PathTo($"game-{++packCount}.pack");

        using (FileStream pack = File.Create(path))
        {
            PackWriter.Write(pack, new TextSource(Files));
        }

        GameData data = GameData.OpenPack(path);
        opened.Add(data);
        return data;
    }

    public void WriteMod(string name, string contents)
    {
        Write(ModsFolder, name, contents);
    }

    public void ChangeGameFile(string name, string contents)
    {
        Write(GameFolder, name, contents);
    }

    public string ReadGameFile(string name)
    {
        return File.ReadAllText(Path.Combine(GameFolder, name));
    }

    public void Dispose()
    {
        opened.ForEach(data => data.Dispose());
        folder.Dispose();
    }

    private PlayerFiles CreatePlayerFiles(GameData data, Func<string, Stream>? createArchiveFile)
    {
        PlayerFiles files = PlayerFiles.InFoldersBeforeStart(OwnFolder, ProgramFolder, data, new FixedClock());

        if (createArchiveFile is not null)
        {
            files.CreateArchiveFile = createArchiveFile;
        }

        return files;
    }

    private static void Write(string folder, string name, string contents)
    {
        string path = Path.Combine(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            return new DateTimeOffset(Today, new TimeOnly(12, 0), TimeSpan.Zero);
        }
    }

    private sealed class TextSource(Dictionary<string, string> files) : IDataSource
    {
        public IReadOnlyCollection<string> FileNames => files.Keys;

        public byte[] Read(string name)
        {
            return Encoding.UTF8.GetBytes(files[name]);
        }

        public string Describe(string name)
        {
            return name;
        }

        public void Dispose()
        {
        }
    }
}
