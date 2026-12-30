// 261230_code
// 261230_documentation
namespace Shvlchck.Core.Portable;

/// <summary>
/// The folder <c>data</c> beside a game, which has the saved games in <c>save</c>, the settings in <c>config</c> and the game's own files in
/// <c>game</c>.
/// </summary>
/// <param name="path">The whole path of the folder. It does not have to exist.</param>
/// <param name="gameName">What tells the game apart from all others, which is written into the folder.</param>
internal sealed class PortableFolder(string path, string gameName)
{
    public const string FolderName = "data";

    private const string SavesName = "save";
    private const string SettingsName = "config";
    private const string GameName = "game";

    /// <summary>What players call the folder with the game's own files.</summary>
    public const string GameDisplayName = FolderName + "/" + GameName;

    /// <summary>Says whose folder it is. Two games in the same folder would otherwise overwrite each other's files.</summary>
    private const string OwnerFileName = "game.txt";

    /// <summary>Says what the game wrote into the folder with its own files.</summary>
    private const string RecordFileName = "game-files.txt";

    public string FullPath { get; } = path;

    public bool Exists => Directory.Exists(FullPath);

    /// <summary>The folder with the game's own files, which a player can change.</summary>
    public string GameFolder => Path.Combine(FullPath, GameName);

    public string RecordPath => Path.Combine(FullPath, RecordFileName);

    /// <summary>Whether somebody put the game's own files here already, or what is left of them.</summary>
    public bool HasGameFiles => Directory.Exists(GameFolder) || File.Exists(RecordPath);

    private string SavesFolder => Path.Combine(FullPath, SavesName);

    private string SettingsFolder => Path.Combine(FullPath, SettingsName);

    private string OwnerPath => Path.Combine(FullPath, OwnerFileName);

    public static PortableFolder Beside(string programFolder, string gameName)
    {
        return new PortableFolder(Path.Combine(programFolder, FolderName), gameName);
    }

    /// <summary>Gives a folder of the same game somewhere else.</summary>
    public PortableFolder WithPath(string otherPath)
    {
        return new PortableFolder(otherPath, gameName);
    }

    /// <summary>
    /// Finds out whether something in the folder is what the game itself makes there for the player's files. The game's own files are none
    /// of them, because a player may have changed them.
    /// </summary>
    public static bool IsMadeByGame(string name)
    {
        return name is SavesName or SettingsName or OwnerFileName;
    }

    /// <summary>Gives the path of a player's file by the name that the game knows.</summary>
    public string GetPath(string name)
    {
        return PlayerFileTree.GetPath(PlayerFileSorting.IsSetting(name) ? SettingsFolder : SavesFolder, name);
    }

    /// <summary>Gives the path of one of the game's own files.</summary>
    public string GetGameFilePath(string name)
    {
        return PlayerFileTree.GetPath(GameFolder, name);
    }

    /// <summary>Lists the files that the game would find here. One that was put into the wrong folder by hand is none of them.</summary>
    /// <exception cref="IOException">The folder cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public IReadOnlyList<string> FindNames()
    {
        return
        [
            .. PlayerFileTree.FindNames(SettingsFolder).Where(PlayerFileSorting.IsSetting),
            .. PlayerFileTree.FindNames(SavesFolder).Where(name => !PlayerFileSorting.IsSetting(name)),
        ];
    }

    /// <summary>Finds out whether another game uses the folder. A folder that a player made has no owner yet.</summary>
    /// <exception cref="IOException">The folder cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public bool BelongsToOtherGame()
    {
        return File.Exists(OwnerPath) && File.ReadLines(OwnerPath).FirstOrDefault()?.Trim() != gameName;
    }

    /// <summary>Makes what the game needs in the folder.</summary>
    /// <exception cref="IOException">Nothing can be written there.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public void Prepare()
    {
        Directory.CreateDirectory(SavesFolder);
        Directory.CreateDirectory(SettingsFolder);
        PlayerFileTree.ThrowIfNotWritable(SavesFolder);
        PlayerFileTree.ThrowIfNotWritable(SettingsFolder);

        if (!File.Exists(OwnerPath))
        {
            File.WriteAllText(OwnerPath, $"{gameName}\nThis folder has the saved games, the settings and the files of the game beside it.\n");
        }
    }
}
