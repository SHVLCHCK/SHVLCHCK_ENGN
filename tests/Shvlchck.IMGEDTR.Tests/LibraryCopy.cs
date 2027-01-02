// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Manuals;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>A copy of the data of the editor with only a few pictures, which a test can change.</summary>
internal sealed class LibraryCopy : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-imgedtr-");

    public LibraryCopy(params string[] names)
    {
        string source = Path.Combine(SavedSchema.FindRepository(), "editors/IMGEDTR/src/data");

        // The links of the real manual lead out of the folder.
        Directory.CreateDirectory(Path.Combine(folder.FullName, "docs/man"));
        File.WriteAllText(Path.Combine(folder.FullName, "docs/man/README.md"), "# IMGEDTR\n");
        CopyFiles(source, Data);
        CopyFiles(Path.Combine(source, "art"), Path.Combine(Data, "art"));
        CopyFiles(Path.Combine(source, "fonts"), Path.Combine(Data, "fonts"));

        foreach (string name in names)
        {
            CopyWithFolders(Path.Combine(source, LibraryPictures.Folder, name), PathTo(name));
        }
    }

    private string Data => Path.Combine(folder.FullName, "src/data");

    public GameData Open()
    {
        return GameData.OpenFolder(Data);
    }

    /// <summary>Packs everything into one file, as the command "export" does, and opens it.</summary>
    public GameData OpenPacked()
    {
        string path = Path.Combine(folder.FullName, "imgedtr.pack");

        using (FileStream pack = File.Create(path))
        using (DataWithManual data = new(new FolderSource(Data), PackedManual.CreateFiles(FolderManual.Read(Data))))
        {
            PackWriter.Write(pack, data);
        }

        return GameData.OpenPack(path);
    }

    public string PathTo(string path)
    {
        return Path.Combine(Data, LibraryPictures.Folder, path);
    }

    /// <summary>Adds a picture once more under another name.</summary>
    public void AddAs(string name, string newName, Action<JsonNode> changeCard)
    {
        CopyFiles(PathTo(name), PathTo(newName));

        foreach (string path in Directory.GetFiles(PathTo(newName)))
        {
            string newPath = Path.Combine(PathTo(newName), Path.GetFileName(path).Replace(name, newName));
            File.Move(path, newPath);

            if (path.EndsWith(".json", StringComparison.Ordinal))
            {
                File.WriteAllText(newPath, File.ReadAllText(newPath).Replace(name, newName));
            }
        }

        string cardPath = Path.Combine(PathTo(newName), "card.json");
        JsonNode card = JsonNode.Parse(File.ReadAllText(cardPath))!;
        changeCard(card);
        File.WriteAllText(cardPath, card.ToJsonString());
    }

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }

    private static void CopyWithFolders(string from, string to)
    {
        CopyFiles(from, to);

        foreach (string folder in Directory.GetDirectories(from))
        {
            CopyWithFolders(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }

    private static void CopyFiles(string from, string to)
    {
        Directory.CreateDirectory(to);

        foreach (string path in Directory.GetFiles(from))
        {
            File.Copy(path, Path.Combine(to, Path.GetFileName(path)));
        }
    }
}
