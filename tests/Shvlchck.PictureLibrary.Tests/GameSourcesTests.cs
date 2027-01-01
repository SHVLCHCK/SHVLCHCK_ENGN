// 270101_code
// 270101_documentation
namespace Shvlchck.PictureLibrary.Tests;

/// <summary>A program without the engine beside it finds the engine through the game.</summary>
public sealed class GameSourcesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-sources-").FullName;

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void AGameInTheEnginesFolderIsBuiltWithThatEngine()
    {
        string engine = AddEngine("engine");
        string data = Directory.CreateDirectory(Path.Combine(engine, "games", "StarCatch", "src", "data")).FullName;

        Assert.Equal(engine, GameSources.FindEngineFolder(data));
    }

    [Theory]
    [InlineData("../engine")]
    [InlineData("../engine/\n")]
    public void AGameWithAFolderOfItsOwnNamesItsEngine(string written)
    {
        string engine = AddEngine("engine");

        Assert.Equal(engine, GameSources.FindEngineFolder(AddGame(written)));
    }

    [Fact]
    public void AnEngineThatIsGoneIsNotFound()
    {
        Assert.Null(GameSources.FindEngineFolder(AddGame("../engine")));
    }

    private string AddEngine(string name)
    {
        string engine = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        File.WriteAllText(Path.Combine(engine, GameSources.SolutionFileName), "");
        return engine;
    }

    /// <returns>The data folder of the game.</returns>
    private string AddGame(string engineFolder)
    {
        string data = Directory.CreateDirectory(Path.Combine(folder, "StarCatch", "src", "data")).FullName;
        File.WriteAllText(Path.Combine(folder, "StarCatch", GameSources.EngineFolderFileName), engineFolder);
        return data;
    }
}
