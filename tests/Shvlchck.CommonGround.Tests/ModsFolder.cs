// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>A folder with files that a player changed, and the game that uses them.</summary>
internal sealed class ModsFolder : IDisposable
{
    /// <summary>The game's own files.</summary>
    public static readonly string DataFolder = Path.Combine(GameFolder.Source, "data");

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>Finds all files that a player can change.</summary>
    public static string[] FindNames()
    {
        return
        [
            .. Directory.GetFiles(DataFolder, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(DataFolder, path).Replace('\\', '/'))
                .Order(StringComparer.Ordinal),
        ];
    }

    public static HeadlessGame<CommonGroundGame> Start(string corner, GameData data, bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(
            start => new CommonGroundGame(start, CornerList.Find(corner)), canTakeScreenshots: canTakeScreenshots, data: data);
    }

    /// <summary>Opens the game's own files, with those in this folder in their place.</summary>
    public GameData OpenData()
    {
        GameData data = GameData.OpenFolder(DataFolder);
        data.UseChangedFiles(folder.FullPath);
        return data;
    }

    public void Write(string name, string contents)
    {
        File.WriteAllText(Prepare(name), contents);
    }

    /// <summary>Makes the folders for a file, and gives its whole path.</summary>
    public string Prepare(string name)
    {
        string path = folder.PathTo(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }
}
