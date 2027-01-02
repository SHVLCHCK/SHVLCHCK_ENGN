// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Engine;
using Shvlchck.Panels;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The games that the editor can copy into, and the folders of those that it remembers.</summary>
internal static class CopyTarget
{
    /// <summary>Makes the list of games.</summary>
    /// <param name="start">What the editor started with.</param>
    public static GameList<GameFolder> CreateList(GameStart start)
    {
        ImageMemory memory = ReadMemory(start);
        GameList<GameFolder> games = new(
            start.Data.Folder,
            () => memory.GameFolders,
            folder =>
            {
                memory = memory with { GameFolders = [.. memory.GameFolders, folder] };
                Remember(start, memory);
            },
            TryOpen,
            GameFolder.Open,
            game => game.DataFolder,
            game => game.Title);
        games.Reload();
        return games;
    }

    /// <summary>Gives the folder of a game, which has its <c>src</c> folder.</summary>
    public static string FindRoot(GameFolder game)
    {
        DirectoryInfo data = new(game.DataFolder);
        DirectoryInfo root = data.Name == "data" && data.Parent is DirectoryInfo above ? above : data;
        return (root.Name == "src" && root.Parent is DirectoryInfo game1 ? game1 : root).FullName;
    }

    /// <summary>Gives a path as the editor writes it: from the engine's folder when it is inside, and otherwise whole. It always has slashes.</summary>
    /// <param name="path">The whole path.</param>
    /// <param name="engineFolder">The engine's repository, or an empty text.</param>
    public static string Describe(string path, string engineFolder)
    {
        string fromEngine = engineFolder.Length == 0 ? path : Path.GetRelativePath(engineFolder, path);
        return (fromEngine.StartsWith("..", StringComparison.Ordinal) ? path : fromEngine).Replace('\\', '/');
    }

    private static GameFolder? TryOpen(string folder)
    {
        try
        {
            return GameFolder.Open(folder);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static ImageMemory ReadMemory(GameStart start)
    {
        try
        {
            return start.PlayerFiles.Read(ImageMemory.FileName, ImageMemory.Format) ?? new ImageMemory();
        }
        catch (ShvlchckException exception)
        {
            Console.Error.WriteLine($"Warning: {exception.Message}");
            return new ImageMemory();
        }
    }

    private static void Remember(GameStart start, ImageMemory memory)
    {
        try
        {
            start.PlayerFiles.Write(ImageMemory.FileName, memory, ImageMemory.Format);
        }
        catch (ShvlchckException exception)
        {
            // Nobody loses work when a folder is forgotten.
            Console.Error.WriteLine($"Warning: {exception.Message}");
        }
    }
}
