// 261227_code
// 261227_documentation
namespace Shvlchck.WellSpoken.Tests;

/// <summary>A copy of the game's data that a test may change.</summary>
internal sealed class TemporaryGameFolder : IDisposable
{
    public TemporaryGameFolder()
    {
        Path = Directory.CreateTempSubdirectory("shvlchck-well-spoken-").FullName;

        foreach (string file in Directory.EnumerateFiles(TestFiles.GameFolder, "*", SearchOption.AllDirectories))
        {
            string copy = System.IO.Path.Combine(Path, System.IO.Path.GetRelativePath(TestFiles.GameFolder, file));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    public string Path { get; }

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
        Directory.Delete(Path, recursive: true);
    }
}
