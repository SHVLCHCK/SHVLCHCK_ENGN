// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Walk.Walks;

/// <summary>Finds which libraries of the engine a space uses, from the first lines of its code.</summary>
internal static partial class UsedParts
{
    /// <summary>What every space uses, so that it says nothing about one of them.</summary>
    private static readonly string[] Everywhere = ["Core", "Engine", "Graphics", "Games"];

    /// <summary>Finds them in the files of a folder.</summary>
    /// <param name="folder">The folder with the code of the space. Without it, nothing is found.</param>
    /// <returns>The names without <c>Shvlchck</c>, such as <c>Fights</c>, in the order of the alphabet.</returns>
    public static IReadOnlyList<string> Find(string folder)
    {
        return !Directory.Exists(folder) ? [] :
        [
            .. Directory.EnumerateFiles(folder, "*.cs")
                .SelectMany(file => UsingLine().Matches(File.ReadAllText(file)))
                .Select(match => match.Groups[1].Value)
                .Except(Everywhere)
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>Turns the name of a space into its folder, such as <c>fights/from-above</c> into <c>Fights/FromAbove</c>.</summary>
    public static string GetFolder(string spaceName)
    {
        return string.Join('/', spaceName.Split('/').Select(part =>
            string.Concat(part.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]))));
    }

    [GeneratedRegex(@"^using Shvlchck\.(\w+)", RegexOptions.Multiline)]
    private static partial Regex UsingLine();
}
