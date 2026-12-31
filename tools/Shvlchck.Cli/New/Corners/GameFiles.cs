// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>The files of a game or of its tests, in memory, by their paths from its folder with slashes.</summary>
/// <remarks>Texts have line endings of a single character. Everything else is only copied.</remarks>
internal sealed partial class GameFiles
{
    private static readonly string[] OutputFolders = ["bin", "obj", "release"];
    private static readonly string[] TextExtensions = [".cs", ".csproj", ".json", ".md"];

    private readonly string folder;

    private GameFiles(string folder)
    {
        this.folder = folder;
    }

    /// <summary>Gets the files that are texts.</summary>
    public SortedDictionary<string, string> Texts { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets all others, such as pictures and sounds.</summary>
    public SortedSet<string> Others { get; } = new(StringComparer.Ordinal);

    /// <summary>Reads files, except what a build or an export made.</summary>
    /// <param name="folder">The full path of the folder.</param>
    /// <param name="parts">The folders in it that count, or none for all.</param>
    public static GameFiles Read(string folder, params string[] parts)
    {
        if (!Directory.Exists(folder))
        {
            throw new NewGameException($"New games are copies of '{folder}', which does not exist. Get it back from Git, then try again.");
        }

        GameFiles files = new(folder);

        foreach (string fullPath in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            string path = Path.GetRelativePath(folder, fullPath).Replace('\\', '/');
            string[] folders = path.Split('/');

            if (folders.Any(OutputFolders.Contains) || (parts.Length > 0 && !parts.Contains(folders[0])))
            {
                continue;
            }

            if (TextExtensions.Contains(Path.GetExtension(path)))
            {
                files.Texts[path] = File.ReadAllText(fullPath).ReplaceLineEndings("\n");
            }
            else
            {
                files.Others.Add(path);
            }
        }

        return files;
    }

    /// <summary>Gets the paths of the C# files.</summary>
    public IEnumerable<string> FindCode()
    {
        return Texts.Keys.Where(path => path.EndsWith(".cs", StringComparison.Ordinal));
    }

    /// <summary>Removes the files for which something is true.</summary>
    public void RemoveWhere(Func<string, bool> isUnneeded)
    {
        foreach (string path in Texts.Keys.Where(isUnneeded).ToList())
        {
            Texts.Remove(path);
        }

        Others.RemoveWhere(path => isUnneeded(path));
    }

    /// <summary>Changes the text of a file.</summary>
    public void Change(string path, Func<string, string> change)
    {
        Texts[path] = change(Texts[path]);
    }

    /// <summary>Writes everything with the name of the new game.</summary>
    /// <param name="target">The full path of the new folder.</param>
    /// <param name="name">The name of the new game.</param>
    /// <param name="adapt">Gets the full path that a text file had and its text, and returns what to write instead.</param>
    public void Write(string target, GameName name, Func<string, string, string>? adapt)
    {
        foreach ((string path, string text) in Texts)
        {
            string adapted = adapt?.Invoke(Path.GetFullPath(Path.Combine(folder, path)), text) ?? text;
            string named = ReplaceName(adapted, name);
            string newPath = CreateFolderFor(target, path, name);
            File.WriteAllText(newPath, path.EndsWith(".cs", StringComparison.Ordinal) ? StarterCopy.DateToday(named) : named);
        }

        foreach (string path in Others)
        {
            File.Copy(Path.Combine(folder, path), CreateFolderFor(target, path, name));
        }
    }

    private static string CreateFolderFor(string target, string path, GameName name)
    {
        string newPath = Path.Combine(target, ReplaceName(path, name));
        Directory.CreateDirectory(Path.GetDirectoryName(newPath)!);
        return newPath;
    }

    private static string ReplaceName(string text, GameName name)
    {
        // All of them in one go, because the new name can contain the old one.
        return Names().Replace(text, found => found.Value switch
        {
            "Common Ground" => name.Title,
            "common-ground" => name.Id,
            "COMMONGROUND" => name.Code.ToUpperInvariant(),
            _ => name.Code,
        });
    }

    [GeneratedRegex("CommonGround|Common Ground|common-ground|COMMONGROUND")]
    private static partial Regex Names();
}
