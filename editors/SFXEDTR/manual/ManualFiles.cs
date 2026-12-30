// 261229_code
// 261229_documentation
using System.Runtime.CompilerServices;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Where the files of the manual are in the repository.</summary>
internal static class ManualFiles
{
    /// <summary>The folder <c>editors/SFXEDTR</c>.</summary>
    public static string EditorFolder { get; } = FindEditorFolder();

    /// <summary>The folder with the pages, the pictures and the animations.</summary>
    public static string Folder { get; } = Path.Combine(EditorFolder, "docs", "man");

    /// <summary>The compiler knows where this file is, so it does not matter from which folder somebody starts the program.</summary>
    private static string FindEditorFolder([CallerFilePath] string thisFile = "")
    {
        return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, ".."));
    }
}
