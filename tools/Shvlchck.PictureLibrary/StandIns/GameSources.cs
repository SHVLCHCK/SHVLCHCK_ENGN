// 270101_code
// 270101_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary;

/// <summary>A game with its code, which a swap of a stand-in changes.</summary>
/// <param name="Game">What knows the data folder and the schemas of the game.</param>
/// <param name="Folder">The whole path of the folder of the game.</param>
/// <param name="TestsFolder">The whole path of the folder with its tests, which may be missing.</param>
internal sealed record GameSources(GameFolder Game, string Folder, string TestsFolder)
{
    /// <summary>The folder of a game that has its code.</summary>
    public const string SourceFolderName = "src";

    /// <summary>The ending of a project file.</summary>
    public const string ProjectExtension = ".csproj";

    /// <summary>The file in the folder of a game outside the engine's repository that says where the engine is.</summary>
    public const string EngineFolderFileName = "engine-folder.txt";

    /// <summary>The file that only the engine's repository has in its folder.</summary>
    public const string SolutionFileName = "Shvlchck.slnx";

    /// <summary>Gets the whole path of the folder with the code.</summary>
    public string SourceFolder => Path.Combine(Folder, SourceFolderName);

    /// <summary>Opens a game.</summary>
    /// <param name="folder">The folder of the game, or its src or data folder.</param>
    /// <param name="engineFolder">The engine's repository.</param>
    /// <exception cref="Core.ShvlchckException">There is no game.</exception>
    /// <exception cref="StandInException">It has no project.</exception>
    public static GameSources Open(string folder, string engineFolder)
    {
        GameFolder game = GameFolder.Open(folder);
        string source = Path.GetDirectoryName(game.DataFolder)!;
        string root = Path.GetDirectoryName(source)!;
        string project = FindProjectFile(source) ?? throw new StandInException(DescribeNoProject(source));
        bool isOutside = File.Exists(Path.Combine(root, EngineFolderFileName));
        return new GameSources(game, root, FindTestsFolder(root, Path.GetFileNameWithoutExtension(project), engineFolder, isOutside));
    }

    /// <summary>Says whether a folder is the engine's repository.</summary>
    public static bool IsEngine(string folder)
    {
        return File.Exists(Path.Combine(folder, SolutionFileName));
    }

    /// <summary>Finds the engine that a game is built with: the one that the game is in, or the one that its file names.</summary>
    /// <param name="folder">Any folder of the game.</param>
    /// <returns>The engine's repository, or null when it is not there.</returns>
    public static string? FindEngineFolder(string folder)
    {
        for (DirectoryInfo? above = new(folder); above is not null; above = above.Parent)
        {
            if (IsEngine(above.FullName))
            {
                return above.FullName;
            }

            string namingFile = Path.Combine(above.FullName, EngineFolderFileName);

            if (File.Exists(namingFile))
            {
                string named = ReadEngineFolder(namingFile);
                return IsEngine(named) ? named : null;
            }
        }

        return null;
    }

    /// <summary>Reads the path in the file of a game with a folder of its own. One that is not whole starts at the game's folder.</summary>
    public static string ReadEngineFolder(string namingFile)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(File.ReadAllText(namingFile).Trim(), Path.GetDirectoryName(namingFile)!));
    }

    /// <summary>Finds the project file in the folder with the code, or null when there is none.</summary>
    public static string? FindProjectFile(string sourceFolder)
    {
        return Directory.Exists(sourceFolder) ? Directory.EnumerateFiles(sourceFolder, "*" + ProjectExtension).FirstOrDefault() : null;
    }

    /// <summary>Says what to do about a folder without a project.</summary>
    public static string DescribeNoProject(string sourceFolder)
    {
        return $"There is no project file in '{sourceFolder}'. Choose the folder of a game that the new command made.";
    }

    /// <summary>A game with a folder of its own has its tests inside, and one in the engine's repository has them beside all others.</summary>
    public static string FindTestsFolder(string gameFolder, string code, string engineFolder, bool isOutside)
    {
        return isOutside ? Path.Combine(gameFolder, "tests") : Path.Combine(engineFolder, "tests", $"Shvlchck.{code}.Tests");
    }
}
