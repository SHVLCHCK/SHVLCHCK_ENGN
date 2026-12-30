// 261229_code
// 261229_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;

namespace Shvlchck.Manuals.Tests;

/// <summary>A small program with a manual, in a folder of its own.</summary>
internal sealed class ManualFolder : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public ManualFolder(string? readme = null)
    {
        Directory.CreateDirectory(folder.PathTo("src", "data"));
        Directory.CreateDirectory(folder.PathTo("docs", "man"));
        WriteGameFile(showsManual: true);

        if (readme is not null)
        {
            WritePage("README.md", readme);
        }
    }

    public string DataFolder => folder.PathTo("src", "data");

    public string PathTo(params string[] parts)
    {
        return folder.PathTo(parts);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    public void WriteGameFile(bool? showsManual)
    {
        GameFile game = new()
        {
            Id = "small",
            Title = "Small",
            Publisher = "Tests",
            Version = "0.1.0",
            Window = new WindowSize { Width = 640, Height = 480 },
            StepsPerSecond = 60,
            ShowsManual = showsManual,
        };
        File.WriteAllBytes(folder.PathTo("src", "data", "game.json"), GameFile.Format.Write(game));
    }

    public void WritePage(string name, string content)
    {
        File.WriteAllText(folder.PathTo("docs", "man", name), content);
    }

    public void WritePicture(string name, int width, int height)
    {
        File.WriteAllBytes(folder.PathTo("docs", "man", name), new Image(width, height).ToPng());
    }

    public GameManual Open()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return GameManual.Open(data);
    }

    /// <summary>Makes the pack that an exported program has inside.</summary>
    public GameData Pack()
    {
        string path = folder.PathTo("game.pack");
        IReadOnlyDictionary<string, byte[]> manual = PackedManual.CreateFiles(FolderManual.Read(DataFolder));

        using (DataWithManual source = new(new FolderSource(DataFolder), manual))
        using (FileStream pack = File.Create(path))
        {
            PackWriter.Write(pack, source);
        }

        return GameData.OpenPack(path);
    }
}
