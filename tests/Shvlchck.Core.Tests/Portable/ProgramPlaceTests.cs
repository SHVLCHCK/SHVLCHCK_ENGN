// 261229_code
// 261229_documentation
using Shvlchck.Core.Portable;

namespace Shvlchck.Core.Tests.Portable;

public sealed class ProgramPlaceTests
{
    private static readonly string Root = Path.GetFullPath("/");
    private static readonly string Temporary = Path.Combine(Root, "temp");

    [Fact]
    public void AProgramIsInItsFolder()
    {
        Assert.Equal(new ProgramPlace(In("Games", "Star"), PortableObstacle.None), Find("Games", "Star", "Star.exe"));
    }

    [Fact]
    public void AMacAppCountsAsOneFile()
    {
        Assert.Equal(
            new ProgramPlace(In("Applications"), PortableObstacle.None), Find("Applications", "Star.app", "Contents", "MacOS", "Star"));
    }

    [Fact]
    public void AFreshDownloadOnAMacIsInAHiddenPlace()
    {
        ProgramPlace place = Find("private", "var", "folders", "x1", "T", "AppTranslocation", "AB12", "d", "Star.app", "Contents", "MacOS", "Star");

        Assert.Equal(PortableObstacle.HiddenPlace, place.Obstacle);
    }

    [Fact]
    public void AProgramInsideItsDownloadIsInATemporaryPlace()
    {
        Assert.Equal(PortableObstacle.TemporaryPlace, Find("temp", "Temp1_Star.zip", "Star.exe").Obstacle);
        Assert.Equal(PortableObstacle.None, Find("temporary games", "Star.exe").Obstacle);
    }

    [Fact]
    public void TheRunningProgramHasAPlace()
    {
        Assert.True(Directory.Exists(ProgramPlace.FindCurrent()?.Folder));
    }

    private static ProgramPlace Find(params string[] path)
    {
        return ProgramPlace.From(In(path), Temporary);
    }

    private static string In(params string[] path)
    {
        return Path.Combine([Root, .. path]);
    }
}
