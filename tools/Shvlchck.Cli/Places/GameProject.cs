// 270101_code
// 270101_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Core.Data;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.Places;

/// <summary>The folders and names of a game that the new command made, or of any other game.</summary>
internal sealed class GameProject
{
    private GameProject(Workplace workplace, GameFolder game, string folder, string code, string testsFolder)
    {
        Workplace = workplace;
        Game = game;
        Folder = folder;
        Code = code;
        TestsFolder = testsFolder;
    }

    /// <summary>Gets where the engine of the game is, and whether the game has a folder of its own.</summary>
    public Workplace Workplace { get; }

    /// <summary>Gets what knows the data folder and the schemas of the game.</summary>
    public GameFolder Game { get; }

    /// <summary>Gets the whole path of the folder of the game.</summary>
    public string Folder { get; }

    /// <summary>Gets the name of the game in the code, such as <c>StarCatch</c>.</summary>
    public string Code { get; }

    /// <summary>Gets the whole path of the folder with the tests, which may be missing.</summary>
    public string TestsFolder { get; }

    /// <summary>Gets the whole path of the folder with the code.</summary>
    public string SourceFolder => Path.Combine(Folder, GameSources.SourceFolderName);

    /// <summary>Gets the whole path of the project file.</summary>
    public string ProjectFile => Path.Combine(SourceFolder, Code + GameSources.ProjectExtension);

    /// <summary>Gets what a swap of a stand-in has to know about the game.</summary>
    public GameSources Sources => new(Game, Folder, TestsFolder);

    /// <summary>Opens a game.</summary>
    /// <param name="folder">The folder of the game, or its src or data folder.</param>
    /// <exception cref="Core.ShvlchckException">There is no game.</exception>
    /// <exception cref="PlaceException">It has no project.</exception>
    /// <exception cref="SetupException">It does not say where its engine is.</exception>
    public static GameProject Open(string folder)
    {
        GameFolder game = GameFolder.Open(folder);
        string source = Path.GetDirectoryName(game.DataFolder)!;
        string root = Path.GetDirectoryName(source)!;
        string project = GameSources.FindProjectFile(source) ?? throw new PlaceException(GameSources.DescribeNoProject(source));
        string code = Path.GetFileNameWithoutExtension(project);

        Workplace workplace = Workplace.FindFrom(root);

        // A game with a folder of its own has its tests inside, and one in the engine's repository has them beside all others.
        string testsFolder = GameSources.FindTestsFolder(root, code, workplace.EngineFolder, workplace.OutsideGameFolder is not null);
        return new GameProject(workplace, game, root, code, testsFolder);
    }
}
