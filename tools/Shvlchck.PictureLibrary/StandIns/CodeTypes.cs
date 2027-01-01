// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.PictureLibrary;

/// <summary>Reads which types C# code declares. The new command and the search for stand-ins use it.</summary>
internal static partial class CodeTypes
{
    /// <summary>Finds the names of all types that a C# file declares.</summary>
    /// <param name="code">The text of the file.</param>
    public static IEnumerable<string> Find(string code)
    {
        return Declarations().Matches(code).Select(match => match.Value);
    }

    [GeneratedRegex(@"(?<=^(internal|public) ((sealed|static|abstract|partial|readonly) )*(class|record struct|record|struct|enum|interface) )\w+", RegexOptions.Multiline)]
    private static partial Regex Declarations();
}
