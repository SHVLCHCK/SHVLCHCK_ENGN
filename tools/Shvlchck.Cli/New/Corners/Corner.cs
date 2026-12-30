// 261230_code
// 261230_documentation
namespace Shvlchck.Cli.New.Corners;

/// <summary>A corner of Common Ground, from which a new game can start.</summary>
/// <param name="Name">Its name, such as green. The folder with its data has it too.</param>
/// <param name="FolderName">The name of the folder with its code, such as Green.</param>
internal sealed record Corner(string Name, string FolderName)
{
    /// <summary>The corner with the story, whose quest leads through all others. A game like it needs them too.</summary>
    private const string StoryCorner = "lane";

    /// <summary>Gets whether a game like this corner keeps the other corners.</summary>
    public bool NeedsAllCorners => Name == StoryCorner;

    /// <summary>Finds all corners of a game: each has a folder for its code with a README.md, and one with the same name for its data.</summary>
    /// <param name="files">The files of the game.</param>
    public static IReadOnlyList<Corner> FindAll(GameFiles files)
    {
        return
        [
            .. from path in files.Texts.Keys
               let parts = path.Split('/')
               where parts is ["src", _, "README.md"]
               let name = parts[1].ToLowerInvariant()
               where files.Texts.Keys.Any(other => other.StartsWith($"src/data/{name}/", StringComparison.Ordinal))
               select new Corner(name, parts[1]),
        ];
    }
}
