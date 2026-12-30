// 261229_code
// 261229_documentation
namespace Shvlchck.Core.Portable;

/// <summary>Copies a player's files to the folder beside the game and back.</summary>
/// <remarks>
/// All copies are written next to their goal and read back first. Only when every one of them is good do they take their place, so a
/// copy that stops halfway changes nothing that the game reads.
/// </remarks>
internal static class PortableCopy
{
    private const string CopyingEnding = ".copying";
    private const string ReplacedEnding = ".before";

    /// <summary>The game is portable whenever it finds the folder, so a folder that is no longer used needs another name.</summary>
    private const string UnusedEnding = "-unused";

    private const int MostMoveTries = 5;

    private static readonly TimeSpan MoveRetryDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Copies the player's own files into the folder beside the game, which has none yet and may not even exist.</summary>
    /// <exception cref="IOException">It did not work, and the game finds everything as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void CopyBesideGame(string ownFolder, PortableFolder data)
    {
        PortableFolder copies = data.WithEnding(CopyingEnding);
        DeleteUnfinishedCopies(copies.FullPath);
        copies.Prepare();

        foreach (string name in PlayerFileTree.FindNames(ownFolder))
        {
            PlayerFileTree.Copy(PlayerFileTree.GetPath(ownFolder, name), copies.GetPath(name));
        }

        if (!data.Exists)
        {
            Move(copies.FullPath, data.FullPath);
            return;
        }

        string replaced = PlayerFileTree.FindFreePath(data.FullPath + ReplacedEnding);
        Move(data.FullPath, replaced);
        TakePlace(copies.FullPath, data.FullPath, replaced);
        BringBackOtherFiles(replaced, data.FullPath);
    }

    /// <summary>Finds out whether copying back would replace files that are different.</summary>
    /// <exception cref="IOException">A file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static bool WouldReplaceOwnFiles(PortableFolder data, string ownFolder)
    {
        return data.FindNames().Any(name =>
        {
            string ownPath = PlayerFileTree.GetPath(ownFolder, name);
            return File.Exists(ownPath) && !PlayerFileTree.AreSame(data.GetPath(name), ownPath);
        });
    }

    /// <summary>
    /// Copies the files beside the game into the player's own folder, and gives the folder beside the game another name. Nothing is deleted.
    /// </summary>
    /// <exception cref="IOException">It did not work, and the folder beside the game is as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void CopyBack(PortableFolder data, string ownFolder)
    {
        string copies = ownFolder + CopyingEnding;
        DeleteUnfinishedCopies(copies);
        IReadOnlyList<string> names = data.FindNames();

        foreach (string name in names)
        {
            PlayerFileTree.Copy(data.GetPath(name), PlayerFileTree.GetPath(copies, name));
        }

        foreach (string name in names)
        {
            string ownPath = PlayerFileTree.GetPath(ownFolder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(ownPath)!);
            File.Move(PlayerFileTree.GetPath(copies, name), ownPath, overwrite: true);
        }

        DeleteUnfinishedCopies(copies);
        Move(data.FullPath, PlayerFileTree.FindFreePath(data.FullPath + UnusedEnding));
    }

    /// <summary>Only copies are deleted, and the files that they were made from are still there.</summary>
    private static void DeleteUnfinishedCopies(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static void TakePlace(string newFolder, string folder, string replaced)
    {
        try
        {
            Move(newFolder, folder);
        }
        catch
        {
            Move(replaced, folder);
            throw;
        }
    }

    /// <summary>
    /// Moves what a player put beside the two folders of the game back to where it was. The copies count already, so what cannot be moved
    /// stays in the replaced folder.
    /// </summary>
    private static void BringBackOtherFiles(string replaced, string folder)
    {
        try
        {
            foreach (string path in Directory.GetFileSystemEntries(replaced).Where(path => !PortableFolder.IsMadeByGame(Path.GetFileName(path))))
            {
                Directory.Move(path, Path.Combine(folder, Path.GetFileName(path)));
            }

            bool hasOnlyOwner = Directory.EnumerateFiles(replaced, "*", SearchOption.AllDirectories)
                .All(path => PortableFolder.IsMadeByGame(Path.GetRelativePath(replaced, path)));

            if (hasOnlyOwner)
            {
                Directory.Delete(replaced, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Nothing is lost. The rest is in a folder beside the game.
        }
    }

    /// <summary>Moves a folder. A program that looks at every new file, such as a virus scanner, can be in the way for a moment.</summary>
    private static void Move(string source, string target)
    {
        for (int tries = 1; ; tries++)
        {
            try
            {
                Directory.Move(source, target);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && tries < MostMoveTries)
            {
                Thread.Sleep(MoveRetryDelay);
            }
        }
    }
}
