// 270101_code
// 270101_documentation
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>
/// The files in the folder start, which start the shelf and the editors with a double-click. A Mac file cannot be run by a test on Windows.
/// </summary>
public sealed class StartFileTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    [Theory]
    [InlineData("Shelf")]
    [InlineData("SFXEDTR")]
    [InlineData("IMGEDTR")]
    public void AMacFileCanBeRunByAMac(string name)
    {
        string text = Read($"start/MacOS/{name}.command");

        Assert.StartsWith("#!/bin/bash\n", text);
        Assert.DoesNotContain('\r', text);
        Assert.Contains("cd \"$(dirname \"$0\")/../..\"", text);
    }

    [Theory]
    [InlineData("start/Windows/Shelf.cmd", @"editors\Shelf\src", @"tools\Shvlchck.Cli -- setup", @"cd /d ""%~dp0..\..""")]
    [InlineData("start/Windows/SFXEDTR.cmd", @"editors\SFXEDTR\src", @"tools\Shvlchck.Cli -- setup", @"cd /d ""%~dp0..\..""")]
    [InlineData("start/Windows/IMGEDTR.cmd", @"editors\IMGEDTR\src", @"tools\Shvlchck.Cli -- setup", @"cd /d ""%~dp0..\..""")]
    [InlineData("start/MacOS/Shelf.command", "editors/Shelf/src", "tools/Shvlchck.Cli -- setup", "/../..")]
    [InlineData("start/MacOS/SFXEDTR.command", "editors/SFXEDTR/src", "tools/Shvlchck.Cli -- setup", "/../..")]
    [InlineData("start/MacOS/IMGEDTR.command", "editors/IMGEDTR/src", "tools/Shvlchck.Cli -- setup", "/../..")]
    public void EveryFileSetsUpAndBuildsFromTheEnginesFolder(string path, string project, string setup, string change)
    {
        string text = Read(path).Replace("\"\"", "\"");

        Assert.Contains(change.Replace("\"\"", "\""), text);
        Assert.Contains(setup, text);
        Assert.Contains($"dotnet build {project}", text);
        Assert.Contains("https://dotnet.microsoft.com/download/dotnet/11.0", text);
        Assert.True(Directory.Exists(Path.Combine(Repository, project.Replace('\\', '/'))));
    }

    [Theory]
    [InlineData(true, @"C:\Games")]
    [InlineData(false, "/Users/you/Games")]
    public void TheExampleFolderFitsTheComputer(bool isWindows, string expected)
    {
        Assert.Equal(expected, GameMaker.FindExampleFolder(isWindows));
    }

    private static string Read(string path)
    {
        return File.ReadAllText(Path.Combine(Repository, path));
    }
}
