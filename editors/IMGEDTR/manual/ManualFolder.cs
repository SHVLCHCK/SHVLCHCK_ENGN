// 270101_code
// 270101_documentation
using System.Runtime.CompilerServices;

namespace Shvlchck.Editors.IMGEDTR.Manual;

/// <summary>Where the files of the manual are in the repository.</summary>
internal static class ManualFolder
{
    /// <summary>The folder <c>editors/IMGEDTR</c>.</summary>
    public static string Editor { get; } = FindEditor();

    /// <summary>The folder with the pages and their pictures.</summary>
    public static string Pages { get; } = Path.Combine(Editor, "docs", "man");

    /// <summary>The compiler knows where this file is, so it does not matter from which folder somebody starts the program.</summary>
    private static string FindEditor([CallerFilePath] string thisFile = "")
    {
        return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, ".."));
    }
}
