// 270101_code
// 270101_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Tests.Data;

public sealed class FileChangesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-changes-").FullName;

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void FilesThatAreKeptStay()
    {
        using (FileChanges changes = new())
        {
            changes.Write(PathTo("new/deep/first.txt"), [1]);
            changes.Keep();
        }

        Assert.Equal([1], File.ReadAllBytes(PathTo("new/deep/first.txt")));
    }

    /// <summary>A file that is a folder cannot be written, so the last of three fails.</summary>
    [Fact]
    public void EverythingIsAsItWasWhenOneCannotBeWritten()
    {
        File.WriteAllBytes(PathTo("old.txt"), [7]);
        Directory.CreateDirectory(PathTo("blocked.txt"));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() =>
        {
            using FileChanges changes = new();
            changes.Write(PathTo("old.txt"), [8]);
            changes.Write(PathTo("new/deep/first.txt"), [1]);
            changes.Write(PathTo("blocked.txt"), [1]);
            changes.Keep();
        });

        Assert.Contains("SHV3007", mistake.Message, StringComparison.Ordinal);
        Assert.Equal([7], File.ReadAllBytes(PathTo("old.txt")));
        Assert.Equal(["blocked.txt", "old.txt"], Directory.EnumerateFileSystemEntries(folder).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void ADeletedFileIsBackUnlessTheChangesAreKept()
    {
        File.WriteAllBytes(PathTo("old.txt"), [7]);

        using (FileChanges changes = new())
        {
            changes.Delete(PathTo("old.txt"));
            changes.Delete(PathTo("never-there.txt"));
            Assert.False(File.Exists(PathTo("old.txt")));
        }

        Assert.Equal([7], File.ReadAllBytes(PathTo("old.txt")));

        using (FileChanges changes = new())
        {
            changes.Delete(PathTo("old.txt"));
            changes.Keep();
        }

        Assert.False(File.Exists(PathTo("old.txt")));
    }

    private string PathTo(string name)
    {
        return Path.Combine(folder, name);
    }
}
