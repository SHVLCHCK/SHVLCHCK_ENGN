// 270101_code
// 270101_documentation
namespace Shvlchck.Core.Data;

/// <summary>Writes and deletes several files that belong together. Everything is as it was again, unless <see cref="Keep"/> is called before it is disposed.</summary>
internal sealed class FileChanges : IDisposable
{
    /// <summary>What was there before each change, or null for nothing.</summary>
    private readonly Stack<(string Path, byte[]? Before)> changed = [];

    private readonly Stack<string> newFolders = [];

    /// <summary>Writes one file whole or not at all.</summary>
    /// <param name="path">The path of the file. Its folder is made when it is missing.</param>
    /// <param name="contents">What the file will hold.</param>
    /// <param name="canReplace">Whether a file that is there may be replaced. Without that, writing fails when there is one.</param>
    /// <exception cref="ShvlchckException">Thrown when it cannot be written. An old one is still as it was.</exception>
    public void Write(string path, byte[] contents, bool canReplace = true)
    {
        try
        {
            AddFolder(Path.GetDirectoryName(path)!);
            byte[]? before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            FileReplacement.Write(path, contents, canReplace);
            changed.Push((path, before));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                DataErrorCodes.FileNotWritten,
                $"Could not write '{path}'. {exception.Message} Close other programs that use it, then try again.",
                exception);
        }
    }

    /// <summary>Deletes a file. Nothing happens when it is not there.</summary>
    /// <param name="path">The path of the file.</param>
    /// <exception cref="ShvlchckException">Thrown when it cannot be deleted.</exception>
    public void Delete(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            byte[] before = File.ReadAllBytes(path);
            File.Delete(path);
            changed.Push((path, before));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                DataErrorCodes.FileNotWritten,
                $"Could not delete '{path}'. {exception.Message} Close other programs that use it, then try again.",
                exception);
        }
    }

    /// <summary>Says that all changes stay.</summary>
    public void Keep()
    {
        changed.Clear();
        newFolders.Clear();
    }

    /// <summary>Undoes the changes, if nobody said that they stay.</summary>
    public void Dispose()
    {
        while (changed.TryPop(out (string Path, byte[]? Before) change))
        {
            TryUndo(() =>
            {
                if (change.Before is null)
                {
                    File.Delete(change.Path);
                }
                else
                {
                    FileReplacement.Write(change.Path, change.Before);
                }
            });
        }

        while (newFolders.TryPop(out string? folder))
        {
            TryUndo(() => Directory.Delete(folder));
        }
    }

    /// <summary>The error that stopped the changes is the one to report, and not one from undoing them.</summary>
    private static void TryUndo(Action undo)
    {
        try
        {
            undo();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Somebody else uses the file now, so it stays.
        }
    }

    private void AddFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            return;
        }

        if (Path.GetDirectoryName(folder) is string above)
        {
            AddFolder(above);
        }

        Directory.CreateDirectory(folder);
        newFolders.Push(folder);
    }
}
