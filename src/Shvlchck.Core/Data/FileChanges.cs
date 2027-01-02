// 270101_code
// 270101_documentation
namespace Shvlchck.Core.Data;

/// <summary>
/// Writes and deletes several files that belong together: all of them, or none. What a file held before is kept beside it until all is
/// done, so even a full disk or a program that stops halfway loses nothing.
/// </summary>
internal sealed class FileChanges
{
    private const string BeforeExtension = "~before";

    private const int UndoAttempts = 5;

    /// <summary>A program that looks for viruses holds each new file only for a moment.</summary>
    private static readonly TimeSpan PauseBetweenAttempts = TimeSpan.FromMilliseconds(100);

    /// <summary>The files that were changed, each with the file that has its old contents, or null when there was nothing before.</summary>
    private readonly Stack<(string Path, string? Before)> changed = [];

    private readonly Stack<string> newFolders = [];

    private FileChanges()
    {
    }

    /// <summary>Makes changes that belong together. After an error, everything is as it was.</summary>
    /// <param name="change">Makes the changes.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file cannot be written or deleted. When another program also keeps a file from coming back, the message names it, and the
    /// file beside it that has the old contents.
    /// </exception>
    public static void Make(Action<FileChanges> change)
    {
        FileChanges changes = new();

        try
        {
            change(changes);
        }
        catch (Exception error)
        {
            changes.Undo(error);
            throw;
        }

        changes.ForgetBefore();
    }

    /// <summary>Writes one file whole or not at all.</summary>
    /// <param name="path">The path of the file. Its folder is made when it is missing.</param>
    /// <param name="contents">What the file will hold.</param>
    /// <param name="canReplace">Whether a file that is there may be replaced. Without that, writing fails when there is one.</param>
    /// <exception cref="ShvlchckException">Thrown when it cannot be written. An old one is still as it was.</exception>
    public void Write(string path, byte[] contents, bool canReplace = true)
    {
        Change(path, "write", () =>
        {
            AddFolder(Path.GetDirectoryName(path)!);
            KeepBefore(path, () => FileReplacement.Write(path, contents, canReplace));
        });
    }

    /// <summary>Deletes a file. Nothing happens when it is not there.</summary>
    /// <param name="path">The path of the file.</param>
    /// <exception cref="ShvlchckException">Thrown when it cannot be deleted.</exception>
    public void Delete(string path)
    {
        if (File.Exists(path))
        {
            Change(path, "delete", () => KeepBefore(path, () => File.Delete(path)));
        }
    }

    private static void Change(string path, string verb, Action change)
    {
        try
        {
            change();
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            throw new ShvlchckException(
                DataErrorCodes.FileNotWritten,
                $"Could not {verb} '{path}'. {exception.Message} Close other programs that use it, then try again.",
                exception);
        }
    }

    private void KeepBefore(string path, Action change)
    {
        string? before = File.Exists(path) ? FileReplacement.WriteBeside(path, BeforeExtension, File.ReadAllBytes(path)) : null;

        try
        {
            change();
        }
        catch
        {
            TryDelete(before);
            throw;
        }

        changed.Push((path, before));
    }

    /// <summary>Brings back every file that it can. One that another program holds does not keep the others from coming back.</summary>
    /// <param name="error">What stopped the changes.</param>
    private void Undo(Exception error)
    {
        List<string> left = [];

        while (changed.TryPop(out (string Path, string? Before) change))
        {
            if (!TryBringBack(change.Path, change.Before))
            {
                left.Add(change.Before is null ? $"'{change.Path}' is new" : $"'{change.Path}' had the contents that are in '{change.Before}' now");
            }
        }

        while (newFolders.TryPop(out string? folder))
        {
            Try(() => Directory.Delete(folder));
        }

        if (left.Count > 0)
        {
            throw new ShvlchckException(
                DataErrorCodes.FileNotWritten,
                $"Something went wrong, and not every file could be brought back, because another program uses it: {string.Join(", ", left)}. "
                    + $"Close that program, then put the old files back by hand. This went wrong first: {error.Message}",
                error);
        }
    }

    private static bool TryBringBack(string path, string? before)
    {
        for (int attempt = 1; attempt <= UndoAttempts; attempt++)
        {
            if (Try(() => BringBack(path, before)))
            {
                return true;
            }

            if (attempt < UndoAttempts)
            {
                Thread.Sleep(PauseBetweenAttempts);
            }
        }

        return false;
    }

    private static void BringBack(string path, string? before)
    {
        if (before is null)
        {
            File.Delete(path);
        }
        else
        {
            File.Move(before, path, overwrite: true);
        }
    }

    /// <summary>All changes stay, so nobody needs the old contents.</summary>
    private void ForgetBefore()
    {
        foreach ((_, string? before) in changed)
        {
            TryDelete(before);
        }
    }

    private static void TryDelete(string? path)
    {
        if (path is not null)
        {
            Try(() => File.Delete(path));
        }
    }

    private static bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            return false;
        }
    }

    private static bool IsFileError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException;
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
