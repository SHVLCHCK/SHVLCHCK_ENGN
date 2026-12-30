// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>Where the files of the engine's repository can be read on the web. No other place in the code has the address.</summary>
internal static class EnginePages
{
    /// <summary>The folder with the engine's documents.</summary>
    public const string DocumentsAddress = RepositoryAddress + "/blob/main/docs/";

    private const string RepositoryAddress = "https://github.com/SHVLCHCK/SHVLCHCK_ENGN";

    /// <summary>Gives the address of a file or a folder.</summary>
    /// <param name="path">The path from the repository, with / between folders.</param>
    /// <param name="isFolder">Whether it is a folder.</param>
    public static string Find(string path, bool isFolder)
    {
        string address = $"{RepositoryAddress}/{(isFolder ? "tree" : "blob")}/main/";
        return address + string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
    }
}
