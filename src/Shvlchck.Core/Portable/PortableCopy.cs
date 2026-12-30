// 261230_code
// 261230_documentation
namespace Shvlchck.Core.Portable;

/// <summary>Copies a player's files to the folder beside the game and back.</summary>
/// <remarks>
/// All copies are written next to their goal and read back first. Only when every one of them is good do they take their place, so a
/// copy that fails changes nothing. The folder for the copies is always a new one, so nothing that was there before is deleted.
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
        PortableFolder copies = data.WithPath(PlayerFileTree.FindFreePath(data.FullPath + CopyingEnding));

        try
        {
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
        finally
        {
            // After a success it has taken its place and is not there any more.
            TryDeleteCopies(copies.FullPath);
        }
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
    /// Copies the files beside the game into the player's own folder, and gives the folder beside the game another name. The files that
    /// they replace are kept until everything worked. After that they are gone, and the folder beside the game is not deleted.
    /// </summary>
    /// <exception cref="IOException">It did not work, and both folders have their files as before.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void CopyBack(PortableFolder data, string ownFolder)
    {
        string copies = PlayerFileTree.FindFreePath(ownFolder + CopyingEnding);

        try
        {
            IReadOnlyList<string> names = data.FindNames();

            foreach (string name in names)
            {
                PlayerFileTree.Copy(data.GetPath(name), PlayerFileTree.GetPath(copies, name));
            }

            OwnFileReplacement replacement = new(copies, ownFolder, PlayerFileTree.FindFreePath(ownFolder + ReplacedEnding));

            try
            {
                foreach (string name in names)
                {
                    replacement.Replace(name);
                }

                Move(data.FullPath, PlayerFileTree.FindFreePath(data.FullPath + UnusedEnding));
            }
            catch
            {
                replacement.Undo();
                throw;
            }

            replacement.ForgetOldFiles();
        }
        finally
        {
            TryDeleteCopies(copies);
        }
    }

    /// <summary>
    /// Deletes a folder for copies that this class made. The files that they were made from are still there, so it does not matter when
    /// this does not work.
    /// </summary>
    private static void TryDeleteCopies(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder is left beside the goal. The next copy takes another name.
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
