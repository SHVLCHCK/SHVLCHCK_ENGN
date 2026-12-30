// 261229_code
// 261229_documentation
namespace Shvlchck.Core.Portable;

/// <summary>The folder <c>data</c> beside a game, which has the saved games in <c>save</c> and the settings in <c>config</c>.</summary>
/// <param name="path">The whole path of the folder. It does not have to exist.</param>
/// <param name="gameName">What tells the game apart from all others, which is written into the folder.</param>
internal sealed class PortableFolder(string path, string gameName)
{
    public const string FolderName = "data";

    private const string SavesName = "save";
    private const string SettingsName = "config";

    /// <summary>Says whose folder it is. Two games in the same folder would otherwise overwrite each other's files.</summary>
    private const string OwnerFileName = "game.txt";

    public string FullPath { get; } = path;

    public bool Exists => Directory.Exists(FullPath);

    private string SavesFolder => Path.Combine(FullPath, SavesName);

    private string SettingsFolder => Path.Combine(FullPath, SettingsName);

    private string OwnerPath => Path.Combine(FullPath, OwnerFileName);

    public static PortableFolder Beside(string programFolder, string gameName)
    {
        return new PortableFolder(Path.Combine(programFolder, FolderName), gameName);
    }

    /// <summary>Gives a folder of the same game with an ending after its name.</summary>
    public PortableFolder WithEnding(string ending)
    {
        return new PortableFolder(FullPath + ending, gameName);
    }

    /// <summary>Finds out whether something in the folder is what the game itself makes there.</summary>
    public static bool IsMadeByGame(string name)
    {
        return name is SavesName or SettingsName or OwnerFileName;
    }

    /// <summary>Gives the path of a player's file by the name that the game knows.</summary>
    public string GetPath(string name)
    {
        return PlayerFileTree.GetPath(PlayerFileSorting.IsSetting(name) ? SettingsFolder : SavesFolder, name);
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
            File.WriteAllText(OwnerPath, $"{gameName}\nThis folder has the saved games and the settings of the game beside it.\n");
        }
    }
}
