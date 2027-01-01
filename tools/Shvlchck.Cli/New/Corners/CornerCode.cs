// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>Takes the C# code away that a game with a single corner does not need.</summary>
/// <remarks>
/// What only another corner needs is not written down anywhere, apart from the marks in shared files: a file stays when one of its types is
/// named in a file that stays. So a new file in Common Ground needs no change here.
/// </remarks>
internal static partial class CornerCode
{
    /// <summary>Removes the folders of other corners, the marked paragraphs, and every shared file that nobody uses any more.</summary>
    /// <param name="files">The files of the game.</param>
    /// <param name="corner">The corner that stays.</param>
    /// <param name="others">The other corners.</param>
    public static void KeepOnly(GameFiles files, Corner corner, IReadOnlyList<Corner> others)
    {
        files.RemoveWhere(path => others.Any(other =>
            path.StartsWith($"src/{other.FolderName}/", StringComparison.Ordinal)
            || path.StartsWith($"src/data/{other.Name}/", StringComparison.Ordinal)));
        ApplyMarks(files, [corner.Name]);
        RemoveLinesOf(files, others);
        RemoveUnused(files, $"src/{corner.FolderName}/");
        RemoveUnusedLibraries(files, "src/CommonGround.csproj");
    }

    /// <summary>Applies the marks of all C# files.</summary>
    public static void ApplyMarks(GameFiles files, IReadOnlyCollection<string> keptCorners)
    {
        foreach (string path in files.FindCode().ToList())
        {
            if (CornerMarks.Apply(files.Texts[path], keptCorners) is string kept)
            {
                files.Texts[path] = kept;
            }
            else
            {
                files.Texts.Remove(path);
            }
        }
    }

    /// <summary>Removes the lines that name another corner: its namespace, its entry in the list, and its action in the menus.</summary>
    public static void RemoveLinesOf(GameFiles files, IReadOnlyList<Corner> others)
    {
        string names = string.Join('|', others.Select(other => other.FolderName));
        Regex lines = new($@"(?m)^(using Shvlchck\.Games\.CommonGround\.({names});| *new\(""[a-z]+"", MenuAction\.({names}),.*| +({names}),)\n");

        foreach (string path in files.FindCode().ToList())
        {
            files.Change(path, code => lines.Replace(code, ""));
        }
    }

    /// <summary>Finds the names of all types that a C# file declares.</summary>
    public static IEnumerable<string> FindTypes(string code)
    {
        return Declarations().Matches(code).Select(match => match.Value);
    }

    /// <summary>Finds all words in a C# file, without the lines that only prepare a type for reading files.</summary>
    public static HashSet<string> FindWords(string code)
    {
        return [.. Words().Matches(SerializableLines().Replace(code, "")).Select(match => match.Value)];
    }

    private static void RemoveUnused(GameFiles files, string cornerFolder)
    {
        Dictionary<string, string[]> types = files.FindCode().ToDictionary(path => path, path => FindTypes(files.Texts[path]).ToArray());
        HashSet<string> kept = [.. types.Keys.Where(path => path == "src/Program.cs" || path.StartsWith(cornerFolder, StringComparison.Ordinal))];
        Queue<string> toRead = new(kept);

        while (toRead.TryDequeue(out string? path))
        {
            HashSet<string> words = FindWords(files.Texts[path]);

            foreach (string used in types.Keys.Where(other => !kept.Contains(other) && types[other].Any(words.Contains)).ToList())
            {
                kept.Add(used);
                toRead.Enqueue(used);
            }
        }

        files.RemoveWhere(path => types.ContainsKey(path) && !kept.Contains(path));
        HashSet<string> keptTypes = [.. kept.SelectMany(path => types[path])];

        foreach (string path in kept)
        {
            files.Change(path, code => SerializableLines().Replace(code, line => keptTypes.Contains(line.Groups["type"].Value) ? line.Value : ""));
        }
    }

    /// <summary>Removes the engine's libraries from a project that no line with <c>using</c> names any more.</summary>
    /// <param name="files">The files of the game.</param>
    /// <param name="projectFile">The path of the project.</param>
    public static void RemoveUnusedLibraries(GameFiles files, string projectFile)
    {
        string code = string.Concat(files.FindCode().Select(path => files.Texts[path]));
        files.Change(projectFile, project => References().Replace(project, reference =>
        {
            string library = reference.Groups["library"].Value;
            return library == "Shvlchck.Engine" || Regex.IsMatch(code, $@"(?m)^using {Regex.Escape(library)}[;.]") ? reference.Value : "";
        }));
    }

    [GeneratedRegex(@"(?<=^(internal|public) ((sealed|static|abstract|partial|readonly) )*(class|record struct|record|struct|enum|interface) )\w+", RegexOptions.Multiline)]
    private static partial Regex Declarations();

    [GeneratedRegex(@"\w+")]
    private static partial Regex Words();

    [GeneratedRegex(@"(?m)^\[JsonSerializable\(typeof\((?<type>\w+)\)\)\]\n")]
    private static partial Regex SerializableLines();

    [GeneratedRegex(@"(?m)^ *<ProjectReference Include=""[^""]*/(?<library>Shvlchck\.\w+)\.csproj"" />\n")]
    private static partial Regex References();
}
