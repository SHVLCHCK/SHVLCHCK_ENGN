// 261230_code
// 261228_documentation
using System.Diagnostics;
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed class GameMakerTests : IDisposable
{
    private static readonly string Repository = Path.TrimEndingDirectorySeparator(SavedSchema.FindRepository());
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(20);

    private readonly TemporaryFolder folder = new();
    private readonly FakePrograms programs = new();

    private GameMaker Maker => new(programs, Repository);

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("", "Give the game a name")]
    [InlineData("star", "cannot be the name")]
    [InlineData("Star Catch", "cannot be the name")]
    [InlineData("Ärger", "cannot be the name")]
    [InlineData("Sprite", "already the name of something")]
    public void ANameThatCannotBeUsedSaysWhy(string name, string reason)
    {
        Assert.Contains(reason, Maker.FindProblem(name, folder.FullPath));
    }

    [Theory]
    [InlineData("", "Choose the folder")]
    [InlineData("Games", "Write the whole path")]
    [InlineData(@"C:\Games|more", "Write the whole path")]
    [InlineData(@"C:\Games\what?", "Write the whole path")]
    public void AFolderThatCannotBeUsedSaysWhy(string parent, string reason)
    {
        Assert.Contains(reason, Maker.FindProblem("StarCatch", parent));
    }

    [Theory]
    [InlineData("", "Choose the folder")]
    [InlineData("Games", "Write the whole path")]
    public void ALocationThatCannotBeUsedSaysWhy(string location, string reason)
    {
        Assert.Contains(reason, Maker.FindLocationProblem(location));
    }

    [Fact]
    public void ALocationIsJudgedWithoutAName()
    {
        File.WriteAllText(folder.PathTo("Games"), "a file");

        Assert.Null(Maker.FindLocationProblem(folder.PathTo("NotThereYet")));
        Assert.Contains("is a file", Maker.FindLocationProblem(folder.PathTo("Games")));
        Assert.Contains("engine's folder", Maker.FindLocationProblem(Repository));
    }

    [Fact]
    public void TheEnginesFolderIsRefused()
    {
        Assert.Contains("engine's folder", Maker.FindProblem("StarCatch", Path.Combine(Repository, "games")));
    }

    [Fact]
    public void AFolderThatIsNotEmptyIsRefused()
    {
        Directory.CreateDirectory(folder.PathTo("StarCatch"));
        File.WriteAllText(folder.PathTo("StarCatch", "notes.txt"), "keep me");

        Assert.Contains("is not empty", Maker.FindProblem("StarCatch", folder.FullPath));
        Assert.False(Maker.Make("StarCatch", folder.FullPath));
        Assert.Empty(programs.Started);
        Assert.Equal("keep me", File.ReadAllText(folder.PathTo("StarCatch", "notes.txt")));
    }

    [Fact]
    public void AFileWhereTheFolderWouldBeIsRefused()
    {
        File.WriteAllText(folder.PathTo("Games"), "a file");

        Assert.Contains("is a file", Maker.FindProblem("StarCatch", folder.PathTo("Games")));
    }

    [Fact]
    public void AFolderWithSpacesAndOtherLettersIsFine()
    {
        Assert.Null(Maker.FindProblem("StarCatch", folder.FullPath));
        Assert.Equal(folder.PathTo("StarCatch"), GameMaker.FindGameFolder("StarCatch", $" {folder.FullPath} "));
    }

    [Fact]
    public void TheGameIsMadeWithTheNewCommandAndThenPlayedWithoutAWindow()
    {
        GameMaker maker = Maker;
        string gameFolder = folder.PathTo("StarCatch");

        Assert.True(maker.Make("StarCatch", folder.FullPath));

        Assert.Equal(MakingState.Making, maker.State);
        Assert.Equal(["new", "StarCatch", gameFolder], programs.Last.Arguments.TakeLast(3));
        Assert.Equal(Repository, programs.Last.WorkingFolder);
        Assert.False(maker.Make("Other", folder.FullPath));

        programs.Last.End();
        maker.Step();

        Assert.Equal(MakingState.Checking, maker.State);
        Assert.Equal(["run", "--project", "engine", "--", "run", ".", "--steps", "60"], programs.Last.Arguments);
        Assert.Equal(gameFolder, programs.Last.WorkingFolder);

        programs.Last.End();
        maker.Step();

        Assert.Equal(MakingState.Done, maker.State);
        Assert.Equal(gameFolder, maker.GameFolder);
    }

    [Theory]
    [InlineData(false, "NotMade")]
    [InlineData(true, "CheckFailed")]
    public void AFailureKeepsTheDetails(bool isMade, string expected)
    {
        GameMaker maker = Maker;
        maker.Make("StarCatch", folder.FullPath);

        if (isMade)
        {
            programs.Last.End();
            maker.Step();
        }

        programs.Last.End(1, "New failed. Something broke.");
        maker.Step();

        Assert.Equal(expected, maker.State.ToString());
        Assert.Contains("Something broke", maker.Details);
        maker.Forget();
        Assert.Equal(MakingState.Idle, maker.State);
    }

    /// <summary>Runs the real commands, so that the shelf and the command cannot drift apart.</summary>
    [Fact]
    public async Task AGameOfTheShelfIsTheSameAsOneOfTheCommand()
    {
        GameMaker maker = new(new DotnetStarter(), Repository);
        using TemporaryFolder other = new();
        Assert.True(maker.Make("StarCatch", folder.FullPath));

        await WaitAsync(maker);
        Assert.True(maker.State == MakingState.Done, maker.Details);

        ProcessStartInfo command = new(
            "dotnet",
            ["run", "--project", Path.Combine(Repository, "tools", "Shvlchck.Cli"), "--", "new", "StarCatch", other.PathTo("StarCatch")])
        {
            WorkingDirectory = Repository,
            RedirectStandardOutput = true,
        };
        using Process process = Process.Start(command)!;
        await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, process.ExitCode);

        // Playing the game without a window adds what builds and runs make.
        string[] made = ListFiles(folder.PathTo("StarCatch"));
        Assert.Equal(ListFiles(other.PathTo("StarCatch")), made);
        Assert.All(made, file => Assert.Equal(
            File.ReadAllBytes(other.PathTo("StarCatch", file)), File.ReadAllBytes(folder.PathTo("StarCatch", file))));
    }

    private static string[] ListFiles(string game)
    {
        string[] madeByBuilding = ["artifacts", "bin", "obj"];
        return
        [
            .. Directory.EnumerateFiles(game, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(game, file))
                .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(madeByBuilding.Contains))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Waits for both commands. They build a whole game, which takes under a minute alone and many minutes while all tests of the
    /// repository run, so the limit only catches a command that never ends.
    /// </summary>
    private static async Task WaitAsync(GameMaker maker)
    {
        Stopwatch waited = Stopwatch.StartNew();

        while (maker.IsBusy)
        {
            Assert.True(waited.Elapsed < LongestWait, $"Still {maker.State} after {LongestWait.TotalMinutes} minutes.");
            await Task.Delay(200, TestContext.Current.CancellationToken);
            maker.Step();
        }

        TestContext.Current.TestOutputHelper!.WriteLine($"Made and checked in {waited.Elapsed.TotalSeconds:F0} seconds.");
    }
}
