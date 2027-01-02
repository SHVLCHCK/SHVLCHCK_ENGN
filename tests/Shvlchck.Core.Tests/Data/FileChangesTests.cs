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
    public void ChangesWithoutAnErrorStayAndLeaveNothingElse()
    {
        File.WriteAllBytes(PathTo("old.txt"), [7]);

        FileChanges.Make(changes =>
        {
            changes.Write(PathTo("new/deep/first.txt"), [1]);
            changes.Write(PathTo("old.txt"), [8]);
        });

        Assert.Equal([1], File.ReadAllBytes(PathTo("new/deep/first.txt")));
        Assert.Equal([8], File.ReadAllBytes(PathTo("old.txt")));
        Assert.Equal(["new", "old.txt"], GetNames());
    }

    /// <summary>A file that is a folder cannot be written, so the last of three fails.</summary>
    [Fact]
    public void EverythingIsAsItWasWhenOneCannotBeWritten()
    {
        File.WriteAllBytes(PathTo("old.txt"), [7]);
        Directory.CreateDirectory(PathTo("blocked.txt"));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => FileChanges.Make(changes =>
        {
            changes.Write(PathTo("old.txt"), [8]);
            changes.Write(PathTo("new/deep/first.txt"), [1]);
            changes.Write(PathTo("blocked.txt"), [1]);
        }));

        Assert.Contains("SHV3007", mistake.Message, StringComparison.Ordinal);
        Assert.Equal([7], File.ReadAllBytes(PathTo("old.txt")));
        Assert.Equal(["blocked.txt", "old.txt"], GetNames());
    }

    /// <summary>On Windows, another program that only reads a file keeps it from being replaced.</summary>
    [Fact]
    public void WhatCannotBeBroughtBackIsStillThereAndNamed()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "On other systems, a file can be replaced while another program reads it.");
        File.WriteAllBytes(PathTo("first.txt"), [7]);
        File.WriteAllBytes(PathTo("held.txt"), [6]);
        using FileStream otherProgram = HoldAfterMaking(out ShvlchckException mistake);

        Assert.Equal([7], File.ReadAllBytes(PathTo("first.txt")));
        Assert.Equal([6], File.ReadAllBytes(PathTo("held.txt~before")));
        Assert.Equal(["first.txt", "held.txt", "held.txt~before"], GetNames());
        Assert.Contains("held.txt~before", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("The disk is full.", mistake.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("first.txt", mistake.Message, StringComparison.Ordinal);

        FileStream HoldAfterMaking(out ShvlchckException mistake)
        {
            FileStream? reader = null;

            mistake = Assert.Throws<ShvlchckException>(() => FileChanges.Make(changes =>
            {
                changes.Write(PathTo("first.txt"), [8]);
                changes.Write(PathTo("held.txt"), [8]);
                reader = new FileStream(PathTo("held.txt"), FileMode.Open, FileAccess.Read, FileShare.Read);
                throw new IOException("The disk is full.");
            }));

            return reader!;
        }
    }

    /// <summary>A program that looks for viruses holds a new file only for a moment.</summary>
    [Fact]
    public void AFileThatIsHeldForAMomentComesBack()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "On other systems, a file can be replaced while another program reads it.");
        File.WriteAllBytes(PathTo("held.txt"), [6]);
        Task? release = null;

        _ = Assert.Throws<IOException>(() => FileChanges.Make(changes =>
        {
            changes.Write(PathTo("held.txt"), [8]);
            FileStream reader = new(PathTo("held.txt"), FileMode.Open, FileAccess.Read, FileShare.Read);
            release = Task.Run(async () =>
            {
                await Task.Delay(50);
                await reader.DisposeAsync();
            });
            throw new IOException("The disk is full.");
        }));

        Assert.NotNull(release);
        Assert.Equal([6], File.ReadAllBytes(PathTo("held.txt")));
        Assert.Equal(["held.txt"], GetNames());
    }

    [Fact]
    public void OtherFilesWithTheNamesForAMomentAreLeftAlone()
    {
        string[] others = ["old.txt~before", "old.txt~unfinished"];
        File.WriteAllBytes(PathTo("old.txt"), [7]);
        Assert.All(others, name => File.WriteAllText(PathTo(name), "a draft"));

        FileChanges.Make(changes => changes.Write(PathTo("old.txt"), [8]));

        Assert.Equal([8], File.ReadAllBytes(PathTo("old.txt")));
        Assert.All(others, name => Assert.Equal("a draft", File.ReadAllText(PathTo(name))));
        Assert.Equal(3, GetNames().Length);
    }

    [Fact]
    public void ADeletedFileIsBackAfterAnError()
    {
        File.WriteAllBytes(PathTo("old.txt"), [7]);

        _ = Assert.Throws<InvalidOperationException>(() => FileChanges.Make(changes =>
        {
            changes.Delete(PathTo("old.txt"));
            changes.Delete(PathTo("never-there.txt"));
            Assert.False(File.Exists(PathTo("old.txt")));
            throw new InvalidOperationException();
        }));

        Assert.Equal([7], File.ReadAllBytes(PathTo("old.txt")));

        FileChanges.Make(changes => changes.Delete(PathTo("old.txt")));

        Assert.Empty(GetNames());
    }

    private string?[] GetNames()
    {
        return [.. Directory.EnumerateFileSystemEntries(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal)];
    }

    private string PathTo(string name)
    {
        return Path.Combine(folder, name);
    }
}
