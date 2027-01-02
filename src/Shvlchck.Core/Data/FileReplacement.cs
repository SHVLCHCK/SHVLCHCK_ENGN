// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck.Core.Data;

/// <summary>Replaces files so that the old one stays whole until the new one is complete.</summary>
internal static class FileReplacement
{
    private const string UnfinishedExtension = "~unfinished";

    /// <summary>Writes next to the old file first. Taking the old file's place is one step that cannot stop halfway.</summary>
    /// <param name="path">The path of the file. Its folder must exist.</param>
    /// <param name="contents">What the file will hold.</param>
    /// <param name="canReplace">Whether a file that is there may be replaced. Without that, writing fails when there is one.</param>
    /// <exception cref="IOException">The file cannot be written. An old one is still as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void Write(string path, ReadOnlySpan<byte> contents, bool canReplace = true)
    {
        string unfinishedPath = WriteBeside(path, UnfinishedExtension, contents);

        try
        {
            File.Move(unfinishedPath, path, overwrite: canReplace);
        }
        catch
        {
            TryDelete(unfinishedPath);
            throw;
        }
    }

    /// <summary>Writes a new file beside another one. It never takes the place of a file that is there, whoever made that.</summary>
    /// <param name="path">The path of the other file. Its folder must exist.</param>
    /// <param name="extension">What the name of the new file has at the end.</param>
    /// <param name="contents">What the new file will hold.</param>
    /// <returns>The path of the new file.</returns>
    /// <exception cref="IOException">The file cannot be written. Nothing of it is there.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static string WriteBeside(string path, string extension, ReadOnlySpan<byte> contents)
    {
        string newPath = FindFreePath(path, extension);
        using FileStream file = new(newPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);

        try
        {
            file.Write(contents);
            // Without this, the system could rename the file before its contents are on the disk.
            file.Flush(flushToDisk: true);
            return newPath;
        }
        catch
        {
            file.Dispose();
            TryDelete(newPath);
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

        File.Delete(WriteBeside(path, UnfinishedExtension, []));
    }

    /// <summary>Finds out by its name whether a file is what is left of a write that stopped halfway.</summary>
    public static bool IsUnfinished(string path)
    {
        return path.EndsWith(UnfinishedExtension, StringComparison.Ordinal);
    }

    /// <summary>Counts on when there is a file with the usual name, such as one that is left of a write that stopped halfway.</summary>
    private static string FindFreePath(string path, string extension)
    {
        string freePath = path + extension;

        for (int number = 2; File.Exists(freePath); number++)
        {
            freePath = string.Create(CultureInfo.InvariantCulture, $"{path}~{number}{extension}");
        }

        return freePath;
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
            // It is not the file that anybody reads, so it can stay.
        }
    }
}
