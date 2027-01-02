// 270102_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New;

/// <summary>Takes the C# code away that a new game does not need, and finds the words in code.</summary>
internal static partial class GameCode
{
    /// <summary>Applies the marks of all C# files.</summary>
    /// <param name="files">The files of the game.</param>
    /// <param name="extras">The words in the marks of the extras that the new game has.</param>
    public static void ApplyMarks(GameFiles files, IReadOnlyCollection<string> extras)
    {
        foreach (string path in files.FindCode().ToList())
        {
            if (ExtraMarks.Apply(files.Texts[path], extras) is string kept)
            {
                files.Texts[path] = kept;
            }
            else
            {
                files.Texts.Remove(path);
            }
        }
    }

    /// <summary>Finds all words in a C# file, without the lines that only prepare a type for reading files.</summary>
    public static HashSet<string> FindWords(string code)
    {
        return [.. Words().Matches(SerializableLines().Replace(code, "")).Select(match => match.Value)];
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

    [GeneratedRegex(@"\w+")]
    private static partial Regex Words();

    [GeneratedRegex(@"(?m)^\[JsonSerializable\(typeof\((?<type>\w+)\)\)\]\r?\n")]
    private static partial Regex SerializableLines();

    [GeneratedRegex(@"(?m)^ *<ProjectReference Include=""[^""]*/(?<library>Shvlchck\.\w+)\.csproj"" />\n")]
    private static partial Regex References();
}
