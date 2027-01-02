// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Cli.New;
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>
/// Makes a game in a folder of its own, and does with it what its AGENTS.md says, with the real compiler. None of that may add,
/// change or remove a file in the engine's folder.
/// </summary>
/// <remarks>The engine is a copy, because the builds and tests that run next to this one write into the real folder.</remarks>
public sealed class OutsideGameBuildTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly TemporaryFolder engine = new();

    /// <summary>A space and an apostrophe are in the names of many real folders, and are easy to get wrong.</summary>
    private string GameFolder => folder.PathTo("csb's games", "Star Catch");

    public OutsideGameBuildTests()
    {
        RepositoryCopy.AddEngine(engine);
        RepositoryCopy.Add(engine, "games/Blank", "tests/Shvlchck.Blank.Tests");
        Assert.Equal(
            ExitCode.Success, new NewCommand(TextWriter.Null, TextWriter.Null).Run(engine.FullPath, "StarCatch", GameFolder, "music,best-times,pictures"));
    }

    public void Dispose()
    {
        folder.Dispose();
        engine.Dispose();
    }

    [Fact]
    public async Task AGameIsBuiltTestedCheckedAndPlayedWithoutChangingTheEngine()
    {
        FolderPicture engineBefore = new(engine.FullPath);

        await AssertWorksAsync("Passed!", "test");
        await AssertWorksAsync("No problems found", "run", "--project", "engine", "--", "check", ".");
        await AssertWorksAsync("Ran 5 steps", "run", "--project", "engine", "--", "run", ".", "--steps", "5", "--screenshots", "end");
        await AssertWorksAsync("Files that changed: 0", "run", "--project", "engine", "--", "sounds", ".");

        Assert.True(File.Exists(Path.Combine(GameFolder, "artifacts", "runs", "StarCatch", "step-5.png")));
        engineBefore.AssertNothingChanged();
    }

    /// <summary>The export command gives the title. The same build then writes which engine made the program.</summary>
    [Fact]
    public async Task AnExportedProgramSaysWhichEngineMadeIt()
    {
        await AssertWorksAsync("", "build", "src", "-p:ShvlchckGameTitle=Star Catch", "-p:ShvlchckGameVersion=2.0.0");

        string programPath = Assert.Single(
            Directory.GetFiles(Path.Combine(GameFolder, "src", "bin"), "StarCatch.dll", SearchOption.AllDirectories));
        FileVersionInfo program = FileVersionInfo.GetVersionInfo(programPath);
        Assert.Equal($"Made with SHVLCHCK {EngineInfo.Version}", program.LegalTrademarks);
        Assert.Equal("2.0.0", program.ProductVersion);
    }

    /// <summary>A program finds only the libraries in its .deps.json. An old one would end it with "Could not load file".</summary>
    [Fact]
    public async Task AGameThatWasBuiltBeforeFindsANewLibraryOfTheEngine()
    {
        const string NewLibrary = "Shvlchck.BrandNew";
        await AssertWorksAsync("", "build", "src");
        Directory.CreateDirectory(engine.PathTo("src", NewLibrary));
        File.WriteAllText(engine.PathTo("src", NewLibrary, $"{NewLibrary}.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        await AssertWorksAsync("", "build", "src");

        string listPath = Assert.Single(Directory.GetFiles(Path.Combine(GameFolder, "src", "bin"), "StarCatch.deps.json", SearchOption.AllDirectories));
        Assert.Contains(NewLibrary, File.ReadAllText(listPath), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingEngineIsExplainedWithTheFileToChange()
    {
        string engineFolderFile = Path.Combine(GameFolder, Workplace.EngineFolderFileName);
        File.WriteAllText(engineFolderFile, folder.PathTo("not here"));

        (int exitCode, string output) = await RunDotNetAsync("build");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("SHV1006", output);
        Assert.Contains("not here", output);
        Assert.Contains(Workplace.EngineFolderFileName, output);
        Assert.DoesNotContain("error CS", output);
    }

    [Fact]
    public async Task AProjectOfTheEngineIsRefusedBecauseBuildingItWouldChangeTheEngine()
    {
        FolderPicture engineBefore = new(engine.FullPath);
        string projectPath = Path.Combine(GameFolder, "src", "StarCatch.csproj");
        string physicsProject = engine.PathTo("src", "Shvlchck.Physics", "Shvlchck.Physics.csproj");
        File.WriteAllText(projectPath, File.ReadAllText(projectPath).Replace(
            "</Project>", $"<ItemGroup><ProjectReference Include=\"{physicsProject}\" /></ItemGroup></Project>"));

        (int exitCode, string output) = await RunDotNetAsync("build");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("SHV1007", output);
        Assert.Contains("Shvlchck.Physics", output);
        engineBefore.AssertNothingChanged();
    }

    private Task AssertWorksAsync(string expectedOutput, params string[] arguments)
    {
        return RealDotNet.AssertWorksAsync(GameFolder, expectedOutput, arguments);
    }

    private Task<(int ExitCode, string Output)> RunDotNetAsync(params string[] arguments)
    {
        return RealDotNet.RunAsync(GameFolder, arguments);
    }
}
