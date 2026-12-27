// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>A copy of the game's data that a test may change.</summary>
internal sealed class TemporaryGameFolder : IDisposable
{
    public TemporaryGameFolder()
    {
        Path = Directory.CreateTempSubdirectory("shvlchck-turned-earth-").FullName;

        foreach (string file in Directory.EnumerateFiles(TestFiles.GameFolder, "*", SearchOption.AllDirectories))
        {
            string copy = System.IO.Path.Combine(Path, System.IO.Path.GetRelativePath(TestFiles.GameFolder, file));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }

        Data = GameData.OpenFolder(Path);
    }

    public string Path { get; }

    /// <summary>The folder for a game. It reads each file when the game asks for it.</summary>
    public GameData Data { get; }

    /// <summary>Replaces a part of a file. The part must be there, so that a test never changes nothing.</summary>
    public void Replace(string fileName, string oldText, string newText)
    {
        string path = System.IO.Path.Combine(Path, fileName);
        string text = File.ReadAllText(path);
        Assert.Contains(oldText, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(oldText, newText, StringComparison.Ordinal));
    }

    public void Dispose()
    {
        Data.Dispose();
        Directory.Delete(Path, recursive: true);
    }
}
