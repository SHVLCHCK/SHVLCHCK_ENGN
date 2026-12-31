// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>A copy of the data of the game in a folder, in which a test can make mistakes.</summary>
internal sealed class TestGameFolder : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

    public TestGameFolder()
    {
        using GameData data = TestRoom.OpenGame();

        foreach (string name in data.FileNames)
        {
            string path = GetPath(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data.ReadBytes(name));
        }
    }

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }

    public GameData Open()
    {
        return GameData.OpenFolder(folder.FullName);
    }

    /// <summary>Changes a text in a file. It must be there.</summary>
    public void Change(string fileName, string old, string changed)
    {
        string text = File.ReadAllText(GetPath(fileName)).ReplaceLineEndings("\n");
        Assert.Contains(old, text);
        File.WriteAllText(GetPath(fileName), text.Replace(old, changed, StringComparison.Ordinal));
    }

    public void Remove(string fileName)
    {
        File.Delete(GetPath(fileName));
    }

    private string GetPath(string name)
    {
        return Path.Combine(folder.FullName, name);
    }
}
