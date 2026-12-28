// 261228_code
// 261228_documentation
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>The files that start the shelf with a double-click. Neither can be run by a test on the other system.</summary>
public sealed class StartFileTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    [Fact]
    public void TheMacFileCanBeRunByAMac()
    {
        string text = File.ReadAllText(Path.Combine(Repository, "SHVLCHCK.command"));

        Assert.StartsWith("#!/bin/bash\n", text);
        Assert.DoesNotContain('\r', text);
    }

    [Theory]
    [InlineData("SHVLCHCK.cmd", @"editors\Shelf\src", @"tools\Shvlchck.Cli -- setup")]
    [InlineData("SHVLCHCK.command", "editors/Shelf/src", "tools/Shvlchck.Cli -- setup")]
    public void BothFilesSetUpAndBuildTheShelf(string name, string shelf, string setup)
    {
        string text = File.ReadAllText(Path.Combine(Repository, name));

        Assert.Contains(setup, text);
        Assert.Contains($"dotnet build {shelf}", text);
        Assert.Contains("https://dotnet.microsoft.com/download/dotnet/11.0", text);
    }

    [Theory]
    [InlineData(true, @"C:\Games")]
    [InlineData(false, "/Users/you/Games")]
    public void TheExampleFolderFitsTheComputer(bool isWindows, string expected)
    {
        Assert.Equal(expected, GameMaker.FindExampleFolder(isWindows));
    }
}
