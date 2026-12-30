// 261228_code
// 261228_documentation
namespace Shvlchck.Cli.New;

/// <summary>Which folder can take a new game of its own. The shelf in editors/Shelf has the same rules, from this file.</summary>
internal static class NewGameFolder
{
    /// <summary>
    /// A new Git repository without any files is empty enough, and so is a folder with the files that somebody has collected for the
    /// game.
    /// </summary>
    private static readonly string[] AllowedEntries = [".git", "resources"];

    /// <param name="engineFolder">The engine's repository.</param>
    /// <param name="gameFolder">The full path of the new folder.</param>
    /// <param name="name">The name of the game.</param>
    /// <exception cref="NewGameException">The folder cannot be used. The message says why.</exception>
    public static void ThrowIfUnusable(string engineFolder, string gameFolder, GameName name)
    {
        if (IsInside(engineFolder, gameFolder))
        {
            throw new NewGameException(
                $"'{gameFolder}' is in the engine's folder. Choose a folder somewhere else, or leave the folder out to make the game "
                    + $"in games/{name.Code}.");
        }

        if (File.Exists(gameFolder))
        {
            throw new NewGameException($"'{gameFolder}' is a file. Choose another name for the folder.");
        }

        if (Directory.Exists(gameFolder)
            && Directory.EnumerateFileSystemEntries(gameFolder).Any(path => !AllowedEntries.Contains(Path.GetFileName(path))))
        {
            throw new NewGameException(
                $"The folder '{gameFolder}' is not empty, and nothing in it was changed. Choose an empty folder, or one that does "
                    + "not exist yet.");
        }
    }

    /// <summary>Whether a folder is the engine's folder or somewhere in it.</summary>
    public static bool IsInside(string engineFolder, string folder)
    {
        string wayFromEngine = Path.GetRelativePath(engineFolder, folder);
        return !Path.IsPathRooted(wayFromEngine) && wayFromEngine.Split(Path.DirectorySeparatorChar)[0] != "..";
    }
}
