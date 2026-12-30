// 261230_code
// 261230_documentation
namespace Shvlchck.Core.Data;

/// <summary>Replaces files so that the old one stays whole until the new one is complete.</summary>
internal static class FileReplacement
{
    /// <summary>The names of files that a game or a player chooses cannot have a ~, so no such file is ever taken for a temporary one.</summary>
    private const string UnfinishedExtension = "~unfinished";

    /// <summary>Writes next to the old file first. Taking the old file's place is one step that cannot stop halfway.</summary>
    /// <param name="path">The path of the file. Its folder must exist.</param>
    /// <param name="contents">What the file will hold.</param>
    /// <param name="canReplace">Whether a file that is there may be replaced. Without that, writing fails when there is one.</param>
    /// <exception cref="IOException">The file cannot be written. An old one is still as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void Write(string path, ReadOnlySpan<byte> contents, bool canReplace = true)
    {
        string unfinishedPath = path + UnfinishedExtension;
        using FileStream file = new(unfinishedPath, FileMode.Create, FileAccess.Write, FileShare.None);

        try
        {
            file.Write(contents);
            // Without this, the system could rename the file before its contents are on the disk.
            file.Flush(flushToDisk: true);
            file.Dispose();
            File.Move(unfinishedPath, path, overwrite: canReplace);
        }
        catch
        {
            file.Dispose();
            TryDelete(unfinishedPath);
            throw;
        }
    }

    /// <summary>Finds out whether <see cref="Write"/> would work, without changing the file. Its folder must exist.</summary>
    /// <exception cref="IOException">The file could not be written, for example because another program uses it.</exception>
    /// <exception cref="UnauthorizedAccessException">The system does not allow writing it, or it is a folder.</exception>
    public static void ThrowIfImpossible(string path)
    {
        if (Path.Exists(path))
        {
            // Opening it changes nothing. It fails for a folder, a read-only file and one that another program uses.
            using FileStream oldFile = new(path, FileMode.Open, FileAccess.Write, FileShare.None);
        }

        string unfinishedPath = path + UnfinishedExtension;

        using (new FileStream(unfinishedPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
        }

        File.Delete(unfinishedPath);
    }

    /// <summary>Finds out by its name whether a file is what is left of a write that stopped halfway.</summary>
    public static bool IsUnfinished(string path)
    {
        return path.EndsWith(UnfinishedExtension, StringComparison.Ordinal);
    }

    /// <summary>The error that made the file useless is the one to report, and not one from cleaning up.</summary>
    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The next write replaces it.
        }
    }
}
