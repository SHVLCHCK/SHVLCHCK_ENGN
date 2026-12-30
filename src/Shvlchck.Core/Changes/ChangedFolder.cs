// 261230_code
// 261230_documentation
using Shvlchck.Core.Data;
using Shvlchck.Core.Portable;

namespace Shvlchck.Core.Changes;

/// <summary>A folder with files that count instead of the game's own, such as <c>mods</c>.</summary>
/// <remarks>It is only ever read, so it also works where nothing can be written. The caller takes care of several threads.</remarks>
internal sealed class ChangedFolder
{
    private static readonly EnumerationOptions EveryFile = new()
    {
        RecurseSubdirectories = true,
        // The default skips hidden files without saying so.
        AttributesToSkip = FileAttributes.None,
        IgnoreInaccessible = true,
        // More than any game has. A folder that leads back to itself would otherwise never end.
        MaxRecursionDepth = 16,
    };

    private readonly string path;
    private readonly HashSet<string> names;

    private ChangedFolder(string path, string displayName, HashSet<string> names)
    {
        this.path = path;
        DisplayName = displayName;
        this.names = names;
    }

    /// <summary>What players call the folder, such as <c>data/game</c>.</summary>
    public string DisplayName { get; }

    /// <summary>The files that count.</summary>
    public IReadOnlyCollection<string> Names => names;

    /// <summary>Finds the files of a folder that exists.</summary>
    /// <param name="path">The path of the folder.</param>
    /// <param name="displayName">What players call it.</param>
    /// <param name="gameNames">The names of the game's own files.</param>
    /// <param name="problems">Gets a problem for each file that was surely meant to count, but has a slightly wrong name.</param>
    public static ChangedFolder Open(string path, string displayName, IReadOnlySet<string> gameNames, List<ChangeProblem> problems)
    {
        HashSet<string> names = new(StringComparer.Ordinal);

        foreach (string name in FindFiles(path))
        {
            if (DataNames.FindMistake(name) is null)
            {
                names.Add(name);
            }
            else if (DataNames.Tidy(name) is string rightName && gameNames.Contains(rightName))
            {
                problems.Add(new ChangeProblem($"{displayName}/{name}", $"The name must be exactly '{rightName}'. Rename the file."));
            }
        }

        return new ChangedFolder(path, displayName, names);
    }

    public bool Has(string name)
    {
        return names.Contains(name);
    }

    /// <summary>Forgets a file, so that it does not count any more. The file itself stays as it is.</summary>
    public void Forget(string name)
    {
        names.Remove(name);
    }

    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public byte[] Read(string name)
    {
        return File.ReadAllBytes(PlayerFileTree.GetPath(path, name));
    }

    private static string[] FindFiles(string path)
    {
        try
        {
            return
            [
                .. Directory.EnumerateFiles(path, "*", EveryFile)
                    .Select(file => Path.GetRelativePath(path, file).Replace(Path.DirectorySeparatorChar, '/'))
                    .Order(StringComparer.Ordinal),
            ];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot even be listed changes nothing.
            return [];
        }
    }
}
