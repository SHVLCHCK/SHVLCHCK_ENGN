// 261229_code
// 261229_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Portable;

/// <summary>What copying needs from the folders of a player's files.</summary>
internal static class PlayerFileTree
{
    private const string TestFileName = "write-test";

    public static string GetPath(string folder, string name)
    {
        return Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Lists the files of a folder and of those inside it, by their names with / between folders. A folder that is not there has none.</summary>
    /// <exception cref="IOException">The folder cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static IReadOnlyList<string> FindNames(string folder)
    {
        return Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(name => !DataNames.IsSystemFile(name) && !FileReplacement.IsUnfinished(name))
                .Order(StringComparer.Ordinal)]
            : [];
    }

    /// <summary>Copies a file to the disk and reads it back.</summary>
    /// <exception cref="IOException">The file could not be read or written, or the copy is not the same.</exception>
    /// <exception cref="UnauthorizedAccessException">The system does not allow it.</exception>
    public static void Copy(string sourcePath, string targetPath)
    {
        byte[] contents = File.ReadAllBytes(sourcePath);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        FileReplacement.Write(targetPath, contents);
        File.SetLastWriteTimeUtc(targetPath, File.GetLastWriteTimeUtc(sourcePath));

        if (!File.ReadAllBytes(targetPath).AsSpan().SequenceEqual(contents))
        {
            throw new IOException($"The copy '{targetPath}' is not the same as '{sourcePath}'.");
        }
    }

    public static bool AreSame(string onePath, string otherPath)
    {
        return File.ReadAllBytes(onePath).AsSpan().SequenceEqual(File.ReadAllBytes(otherPath));
    }

    /// <summary>Finds out whether files can be written into a folder that exists. Only trying it gives the right answer on every system.</summary>
    /// <exception cref="IOException">Nothing can be written there.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void ThrowIfNotWritable(string folder)
    {
        FileReplacement.ThrowIfImpossible(Path.Combine(folder, TestFileName));
    }

    /// <summary>Gives a path that nothing has yet: the wanted one, or the same with a number.</summary>
    public static string FindFreePath(string wantedPath)
    {
        string path = wantedPath;

        for (int number = 2; Path.Exists(path); number++)
        {
            path = $"{wantedPath}-{number}";
        }

        return path;
    }
}
