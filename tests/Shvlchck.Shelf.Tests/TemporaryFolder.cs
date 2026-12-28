// 261228_code
// 261228_documentation
namespace Shvlchck.Shelf.Tests;

/// <summary>A folder with a space and letters such as ä in its name, which many players' folders have.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public TemporaryFolder()
    {
        FullPath = Directory.CreateTempSubdirectory("shvlchck shelf ärger ").FullName;
    }

    public string FullPath { get; }

    public string PathTo(params string[] parts)
    {
        return Path.Combine([FullPath, .. parts]);
    }

    public void Dispose()
    {
        Directory.Delete(FullPath, recursive: true);
    }
}
