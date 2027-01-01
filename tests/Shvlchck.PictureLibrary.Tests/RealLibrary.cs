// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>The library in this repository.</summary>
internal static class RealLibrary
{
    public static string Engine { get; } = SavedSchema.FindRepository();

    public static string Folder { get; } = Path.Combine(Engine, PictureShelf.DataFolder);

    public static PictureShelf Shelf { get; } = ReadShelf();

    /// <summary>Reads a picture or another PNG of the repository.</summary>
    public static Image LoadImage(string path)
    {
        using GameData data = GameData.OpenFolder(Path.GetDirectoryName(path)!);
        return Image.Load(data, Path.GetFileName(path));
    }

    /// <summary>Reads a text file. Git may have given it other ends of lines.</summary>
    public static string ReadText(string path)
    {
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    private static PictureShelf ReadShelf()
    {
        using GameData data = GameData.OpenFolder(Folder);
        return PictureShelf.Read(data);
    }
}
