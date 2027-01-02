// 270102_code
// 261226_documentation
using Shvlchck.Cli.Tests;

namespace Shvlchck.Core.Tests.Data;

public sealed class SafePlayerFilesTests : IDisposable
{
    private const string SaveName = "saves/first.json";

    private static readonly LevelFile Save = new()
    {
        Name = "First",
        IsSecret = false,
        BallSpeed = 7.5f,
        Lives = 3,
        Mood = Mood.Tense,
        Picture = "art/wall.png",
        Background = Color.Black,
        Bricks = [],
        Scores = new Dictionary<string, int>(),
    };

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter warnings = new();
    private readonly SafePlayerFiles files;

    public SafePlayerFilesTests()
    {
        files = new SafePlayerFiles(PlayerFiles.InFolder(folder.FullPath), warnings);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void WhatIsWrittenCanBeReadWithoutAnyWarning()
    {
        Assert.Null(files.Read(SaveName, LevelFile.Format));

        Assert.True(files.Write(SaveName, Save, LevelFile.Format));

        Assert.Equal(3, files.Read(SaveName, LevelFile.Format)?.Lives);
        Assert.Equal(PlayerFileProblem.None, files.Problem);
        Assert.Empty(warnings.ToString());
    }

    [Fact]
    public void ADeletedFileIsGone()
    {
        Assert.True(files.Write(SaveName, Save, LevelFile.Format));
        Assert.True(files.Delete(SaveName));
        Assert.False(File.Exists(folder.PathTo("saves", "first.json")));
        Assert.Null(files.Read(SaveName, LevelFile.Format));

        // There is none to delete, and that is fine too.
        Assert.True(files.Delete(SaveName));
        Assert.Equal(PlayerFileProblem.None, files.Problem);
    }

    [Fact]
    public void AFileThatCannotBeDeletedIsReported()
    {
        Assert.True(files.Write(SaveName, Save, LevelFile.Format));

        // On macOS an open file can be deleted, so the file only cannot go there when its folder is locked.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows keeps a file that a program has open.");
        using FileStream open = File.OpenRead(folder.PathTo("saves", "first.json"));
        Assert.False(files.Delete(SaveName));
        Assert.Equal(PlayerFileProblem.NotSaved, files.Problem);
        Assert.StartsWith("Warning: Could not delete 'saves/first.json'.", warnings.ToString());
    }

    [Fact]
    public void ADamagedFileCountsAsNoneAndIsKept()
    {
        Directory.CreateDirectory(folder.PathTo("saves"));
        File.WriteAllText(folder.PathTo("saves", "first.json"), "{ damaged");

        Assert.Null(files.Read(SaveName, LevelFile.Format));
        Assert.Equal(PlayerFileProblem.Unreadable, files.Problem);
        Assert.StartsWith("Warning: SHV3006", warnings.ToString());

        Assert.True(files.Write(SaveName, Save, LevelFile.Format));
        Assert.Equal("{ damaged", File.ReadAllText(folder.PathTo("saves", "first.json.unreadable")));
    }

    /// <summary>A folder in the place of the file makes the write fail on every system, the way a full disk does.</summary>
    [Fact]
    public void AFailedWriteIsReportedAndDoesNotThrow()
    {
        Directory.CreateDirectory(folder.PathTo("saves", "first.json"));

        Assert.False(files.Write(SaveName, Save, LevelFile.Format));

        Assert.Equal(PlayerFileProblem.NotSaved, files.Problem);
        Assert.StartsWith("Warning: SHV3006", warnings.ToString());
    }
}
