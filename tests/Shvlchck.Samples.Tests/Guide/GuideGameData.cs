// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The data that a reader of the guide has: that of a new game, with the files of one example added.</summary>
internal sealed class GuideGameData : IDisposable
{
    private const string PictureLibrary = "editors/IMGEDTR/src/data/pictures";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-guide-game-");
    private GameData? data;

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
        CopyFiles(Path.Combine(repository, "games/Starter/src/data"), FolderPath);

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
    }

    /// <summary>The data. It is opened when it is used first, so add everything else before.</summary>
    public GameData Data => data ??= GameData.OpenFolder(FolderPath);

    /// <summary>The data folder, which is where a new game has it.</summary>
    public string FolderPath { get; }

    /// <summary>The folder for the manual, which only an example that shows one has.</summary>
    public string ManualPath => Path.Combine(folder.FullName, "docs", "man");

    /// <summary>Copies pictures of the library into the game, as the <c>pictures</c> command does.</summary>
    /// <param name="names">Their names in the list of the command.</param>
    public void AddPictures(params IReadOnlyList<string> names)
    {
        string library = Path.Combine(SavedSchema.FindRepository(), PictureLibrary);

        foreach (string name in names)
        {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(library, name)).Where(file => Path.GetFileName(file) != "card.json"))
            {
                string target = Path.Combine(FolderPath, "pictures", name, Path.GetFileName(file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }
    }

    /// <summary>Gives the game a manual.</summary>
    /// <param name="manualFolder">The folder with the .md files.</param>
    public void AddManual(string manualFolder)
    {
        CopyFiles(Path.Combine(SavedSchema.FindRepository(), "tests/Shvlchck.Samples.Tests/Guide", manualFolder), ManualPath);
    }

    public void Dispose()
    {
        data?.Dispose();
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
