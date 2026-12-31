// 261230_code
// 261230_documentation
using System.Globalization;
using System.IO.Compression;

namespace Shvlchck.Core.Portable;

/// <summary>Packs the folder beside a portable game into a zip, so that nothing of it is lost when the folder goes.</summary>
internal static class DataArchive
{
    private const string UnfinishedEnding = "~unfinished";

    private static readonly EnumerationOptions Everything = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.None,
    };

    /// <summary>Packs all files of a folder, and reads the archive back to make sure that it has all of them.</summary>
    /// <param name="folder">The path of the folder. The archive gets its name with the day, and lies beside it.</param>
    /// <param name="day">The day.</param>
    /// <param name="createFile">Creates the file with a path. Tests use it to fill the disk or to damage the archive.</param>
    /// <returns>The path of the archive.</returns>
    /// <exception cref="IOException">It did not work. There is no archive, and the folder is as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static string Create(string folder, DateOnly day, Func<string, Stream> createFile)
    {
        string path = FindFreePath($"{folder}-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        string unfinishedPath = path + UnfinishedEnding;

        try
        {
            Write(folder, unfinishedPath, createFile);

            if (!HasAllOf(unfinishedPath, folder))
            {
                throw new IOException($"The archive '{unfinishedPath}' does not have everything that is in '{folder}'.");
            }

            PortableCopy.Move(unfinishedPath, path);
            return path;
        }
        catch
        {
            TryDelete(unfinishedPath);
            throw;
        }
    }

    /// <summary>Compares every file in a folder with the one in the archive.</summary>
    /// <returns>Whether the archive can be read and has exactly the files of the folder.</returns>
    /// <exception cref="IOException">A file of the folder cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static bool HasAllOf(string archivePath, string folder)
    {
        try
        {
            using ZipArchive archive = ZipFile.OpenRead(archivePath);
            Dictionary<string, ZipArchiveEntry> entries = archive.Entries
                .Where(entry => !entry.FullName.EndsWith('/'))
                .ToDictionary(entry => entry.FullName, StringComparer.Ordinal);
            string[] names = FindNames(folder);
            return names.Length == entries.Count
                && names.All(name => entries.TryGetValue(name, out ZipArchiveEntry? entry) && IsSame(entry, PlayerFileTree.GetPath(folder, name)));
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>Deletes an archive that this class made while the folder is still there.</summary>
    public static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The folder is still there, so a file too many does no harm.
        }
    }

    private static void Write(string folder, string path, Func<string, Stream> createFile)
    {
        using Stream file = createFile(path);

        using (ZipArchive archive = new(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string name in FindNames(folder))
            {
                archive.CreateEntryFromFile(PlayerFileTree.GetPath(folder, name), name, CompressionLevel.Optimal);
            }
        }

        // The folder goes soon, so the archive has to be on the disk and not only on its way there.
        (file as FileStream)?.Flush(flushToDisk: true);
    }

    /// <summary>Lists all files, also hidden ones and those that no game knows, because somebody may miss them.</summary>
    private static string[] FindNames(string folder)
    {
        return
        [
            .. Directory.EnumerateFiles(folder, "*", Everything)
                .Select(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool IsSame(ZipArchiveEntry entry, string path)
    {
        byte[] contents = File.ReadAllBytes(path);

        if (entry.Length != contents.Length)
        {
            return false;
        }

        byte[] packed = new byte[contents.Length];
        using Stream stream = entry.Open();
        return stream.ReadAtLeast(packed, packed.Length, throwOnEndOfStream: false) == packed.Length && packed.AsSpan().SequenceEqual(contents);
    }

    /// <summary>Two archives of the same day must not replace each other.</summary>
    private static string FindFreePath(string start)
    {
        string path = start + ".zip";

        for (int number = 2; Path.Exists(path); number++)
        {
            path = $"{start}-{number}.zip";
        }

        return path;
    }
}
