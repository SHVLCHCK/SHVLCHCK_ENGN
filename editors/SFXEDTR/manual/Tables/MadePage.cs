// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A page of the manual that the program writes, because it only repeats what the engine knows.</summary>
/// <param name="File">The name of the file.</param>
/// <param name="Write">Writes the whole page.</param>
internal sealed record MadePage(string File, Func<string> Write)
{
    public static IReadOnlyList<MadePage> All { get; } =
    [
        new("Every-Value.md", ValuesPage.Write),
        new("Every-Mistake.md", MistakesPage.Write),
    ];

    public string Path => System.IO.Path.Combine(ManualFiles.Folder, File);
}
