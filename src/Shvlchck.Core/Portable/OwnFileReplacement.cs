// 261230_code
// 261230_documentation
namespace Shvlchck.Core.Portable;

/// <summary>
/// Puts copies in the place of the player's own files, one after the other, and can undo all of it. Each file that is replaced is moved
/// into a folder of its own first.
/// </summary>
/// <param name="copies">The folder with the new files.</param>
/// <param name="ownFolder">The folder of the player, where they go.</param>
/// <param name="oldFiles">A folder that does not exist, for the files that are replaced.</param>
internal sealed class OwnFileReplacement(string copies, string ownFolder, string oldFiles)
{
    /// <summary>The names of the files whose old one was moved away, and of those that are new.</summary>
    private readonly List<string> moved = [];
    private readonly List<string> added = [];

    /// <exception cref="IOException">The file cannot be replaced. <see cref="Undo"/> then brings back all of them.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public void Replace(string name)
    {
        string ownPath = PlayerFileTree.GetPath(ownFolder, name);
        bool isThere = File.Exists(ownPath);
        Directory.CreateDirectory(Path.GetDirectoryName(ownPath)!);

        if (isThere)
        {
            string oldPath = PlayerFileTree.GetPath(oldFiles, name);
            Directory.CreateDirectory(Path.GetDirectoryName(oldPath)!);
            File.Move(ownPath, oldPath);
            moved.Add(name);
        }

        File.Move(PlayerFileTree.GetPath(copies, name), ownPath);

        if (!isThere)
        {
            added.Add(name);
        }
    }

    /// <summary>
    /// Gives the player's folder its old files again. What cannot be moved back stays in the folder for the old files, which is then kept.
    /// </summary>
    public void Undo()
    {
        foreach (string name in added)
        {
            Try(() => File.Delete(PlayerFileTree.GetPath(ownFolder, name)));
        }

        bool isAllBack = true;

        foreach (string name in moved)
        {
            isAllBack &= Try(() => File.Move(PlayerFileTree.GetPath(oldFiles, name), PlayerFileTree.GetPath(ownFolder, name), overwrite: true));
        }

        if (isAllBack)
        {
            ForgetOldFiles();
        }
    }

    /// <summary>Deletes the files that were replaced. Call it only when the new ones count.</summary>
    public void ForgetOldFiles()
    {
        if (Directory.Exists(oldFiles))
        {
            Try(() => Directory.Delete(oldFiles, recursive: true));
        }
    }

    /// <summary>One file that another program holds must not keep the others from coming back.</summary>
    private static bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
