// 261231_code
// 261230_documentation
using Shvlchck.Cli.New;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>
/// Makes a game from each corner of Common Ground in a folder of its own, builds it, runs its own tests, and plays it. None of that may
/// change the engine's folder.
/// </summary>
/// <remarks>The engine is a copy, because the builds and tests that run next to this one write into the real folder.</remarks>
public sealed class LikeCornerBuildTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly TemporaryFolder engine = new();

    private string GameFolder => folder.PathTo("Robot Farm");

    public LikeCornerBuildTests()
    {
        RepositoryCopy.AddEngine(engine);
        RepositoryCopy.Add(
            engine,
            "games/CommonGround/docs",
            "games/CommonGround/src",
            "tests/Shvlchck.CommonGround.Tests",
            "tests/Shvlchck.Cli.Tests/TemporaryFolder.cs");
    }

    public void Dispose()
    {
        folder.Dispose();
        engine.Dispose();
    }

    /// <summary>They are made one after the other in the same folder, so that the engine's libraries are built only once.</summary>
    [Fact]
    public async Task AGameLikeEachCornerPassesItsOwnTestsAndRuns()
    {
        FolderPicture engineBefore = new(engine.FullPath);

        await AssertWorksAsync("green", "test");
        await AssertWorksAsync("hillside", "test");
        await AssertWorksAsync("yard", "test");
        await AssertWorksAsync("cellar", "test");

        // This game is all of Common Ground, whose own tests take long, so only two classes of them run here.
        await AssertWorksAsync(
            "lane", "test", "--project", "tests", "--", "--filter-class", "Shvlchck.RobotFarm.Tests.LaneTests",
            "Shvlchck.RobotFarm.Tests.ChangedFilesTests");

        engineBefore.AssertNothingChanged();
    }

    private async Task AssertWorksAsync(string corner, params string[] testCommand)
    {
        Create(corner);
        await RealDotNet.AssertWorksAsync(GameFolder, "Passed!", testCommand);
        await RealDotNet.AssertWorksAsync(GameFolder, "Ran 5 steps", "run", "--project", "engine", "--", "run", ".", "--steps", "5");
    }

    /// <summary>Makes a game where the last one was, and keeps only what was built.</summary>
    private void Create(string corner)
    {
        string builtFolder = folder.PathTo("built");
        string artifacts = Path.Combine(GameFolder, "artifacts");

        if (Directory.Exists(artifacts))
        {
            Directory.Move(artifacts, builtFolder);
            Directory.Delete(GameFolder, recursive: true);
        }

        Assert.Equal(
            ExitCode.Success, new NewCommand(TextWriter.Null, TextWriter.Null).Run(engine.FullPath, "RobotFarm", GameFolder, corner));

        if (Directory.Exists(builtFolder))
        {
            Directory.Move(builtFolder, artifacts);
        }
    }
}
