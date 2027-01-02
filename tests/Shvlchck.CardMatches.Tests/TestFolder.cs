// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches.Tests;

/// <summary>A folder for data files that is gone after the test.</summary>
internal sealed class TestFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("shvlchck-card-matches-").FullName;

    public void Write(string fileName, string text)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, fileName), text);
    }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
