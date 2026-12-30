// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The data that a reader of the guide has: that of a new game, with the files of one example added.</summary>
internal sealed class GuideGameData : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-guide-game-");

    /// <param name="exampleFolder">The folder with the files of the example.</param>
    /// <param name="fromLibrary">
    /// Files of the effects library to copy in, as the <c>effects</c> command does for a game: from where in the library to where in the data.
    /// </param>
    public GuideGameData(string exampleFolder, params (string From, string To)[] fromLibrary)
        : this([exampleFolder], fromLibrary)
    {
    }

    /// <param name="exampleFolders">The folders with the files of the examples, for one that needs those of an earlier one too.</param>
    /// <param name="fromLibrary">The same as in the other constructor.</param>
    public GuideGameData(IReadOnlyList<string> exampleFolders, params (string From, string To)[] fromLibrary)
    {
        string repository = SavedSchema.FindRepository();
        FolderPath = Path.Combine(folder.FullName, "src", "data");
        CopyFiles(Path.Combine(repository, "games/prototypes/Starter/src/data"), FolderPath);

        foreach (string exampleFolder in exampleFolders)
        {
            CopyFiles(Path.Combine(repository, "tests/Shvlchck.Samples.Tests/Guide", exampleFolder), FolderPath);
        }

        foreach ((string from, string to) in fromLibrary)
        {
            string target = Path.Combine(FolderPath, to);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(repository, "editors/SFXEDTR/src/data", from), target, overwrite: true);
        }

        Data = GameData.OpenFolder(FolderPath);
    }

    public GameData Data { get; }

    /// <summary>The data folder, which is where a new game has it.</summary>
    public string FolderPath { get; }

    /// <summary>The folder for the manual, which only an example that shows one has.</summary>
    public string ManualPath => Path.Combine(folder.FullName, "docs", "man");

    /// <summary>Gives the game a manual.</summary>
    /// <param name="manualFolder">The folder with the .md files.</param>
    public void AddManual(string manualFolder)
    {
        CopyFiles(Path.Combine(SavedSchema.FindRepository(), "tests/Shvlchck.Samples.Tests/Guide", manualFolder), ManualPath);
    }

    public void Dispose()
    {
        Data.Dispose();
        folder.Delete(recursive: true);
    }

    private static void CopyFiles(string source, string targetFolder)
    {
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(targetFolder, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }
}
