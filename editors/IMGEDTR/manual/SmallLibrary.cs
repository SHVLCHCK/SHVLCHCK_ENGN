// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR.Manual;

/// <summary>A copy of the editor's data with a few pictures, some of them new. The real library has no new ones most of the time.</summary>
internal sealed class SmallLibrary : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("imgedtr-manual-");

    /// <param name="newNames">Pictures that get the mark of a new one.</param>
    public SmallLibrary(params string[] newNames)
    {
        string source = Path.Combine(ManualFolder.Editor, "src", "data");
        string copy = Path.Combine(folder.FullName, "src", "data");

        // The editor opens its manual, but no picture of the manual shows it.
        string manual = Directory.CreateDirectory(Path.Combine(folder.FullName, "docs", "man")).FullName;
        File.WriteAllText(Path.Combine(manual, "README.md"), "# IMGEDTR\n");
        CopyFiles(source, copy);

        foreach (string part in new[] { "art", "fonts" })
        {
            CopyFiles(Path.Combine(source, part), Path.Combine(copy, part));
        }

        // The two people show how large things are.
        foreach (string name in newNames.Concat(["talking-baker", "cartoon-baker"]))
        {
            CopyFiles(Path.Combine(source, LibraryPictures.Folder, name), Path.Combine(copy, LibraryPictures.Folder, name));
        }

        foreach (string name in newNames)
        {
            MarkAsNew(Path.Combine(copy, LibraryPictures.Folder, name, "card.json"));
        }

        Data = GameData.OpenFolder(copy);
    }

    public GameData Data { get; }

    public void Dispose()
    {
        Data.Dispose();
        folder.Delete(recursive: true);
    }

    private static void MarkAsNew(string cardPath)
    {
        JsonNode card = JsonNode.Parse(File.ReadAllText(cardPath))!;
        card["isNew"] = true;
        File.WriteAllText(cardPath, card.ToJsonString());
    }

    private static void CopyFiles(string from, string to)
    {
        Directory.CreateDirectory(to);

        foreach (string path in Directory.EnumerateFiles(from))
        {
            File.Copy(path, Path.Combine(to, Path.GetFileName(path)));
        }
    }
}
