// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;

namespace Shvlchck.Spaces.Tests;

/// <summary>A folder with files that a player changed, and the game that uses them.</summary>
internal sealed class ModsFolder : IDisposable
{
    /// <summary>The game's own files.</summary>
    public static readonly string DataFolder = Path.Combine(SpaceGames.Source, "data");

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

    /// <summary>Starts the game in one of its spaces.</summary>
    public static HeadlessGame<SpacesGame> Start(string space, GameData data)
    {
        RedPlaces.Use(space);
        return HeadlessGame.Start(start => new SpacesGame(start, SpaceList.Find(space)), data: data);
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
        string path = folder.PathTo(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }
}
