// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>A manual in the folder in which it was written.</summary>
/// <param name="manual">The pages.</param>
/// <param name="engineFolder">The engine's repository, whose files can be read on the web, or null when the manual is somewhere else.</param>
internal sealed class FolderManual(Manual manual, string? engineFolder) : IManualSource
{
    private const string EngineFileName = "Shvlchck.slnx";
    private const string SourceFolderName = "src";

    private readonly LinkFinder links = new(manual, engineFolder);

    public Manual Manual => manual;

    /// <summary>Reads the manual that belongs to a data folder.</summary>
    /// <param name="dataFolder">The full path of the data folder.</param>
    /// <exception cref="ManualException">Thrown when there is no manual, or it has something that manuals do not use.</exception>
    public static FolderManual Read(string dataFolder)
    {
        string folder = Manual.FindFolder(FindProgramFolder(dataFolder));
        return new FolderManual(Manual.Read(folder), FindEngineFolder(folder));
    }

    public LinkGoal FindGoal(ManualPage page, LinkText link)
    {
        return links.Find(page, link);
    }

    public byte[] ReadPicture(ManualPage page, PictureText picture)
    {
        return File.ReadAllBytes(links.FindPicture(page, picture));
    }

    /// <summary>The data folder is beside the project, which most programs keep in a folder <c>src</c> next to <c>docs</c>.</summary>
    private static string FindProgramFolder(string dataFolder)
    {
        DirectoryInfo projectFolder = Directory.GetParent(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataFolder)))!;
        return projectFolder.Name == SourceFolderName ? projectFolder.Parent!.FullName : projectFolder.FullName;
    }

    private static string? FindEngineFolder(string startingFolder)
    {
        DirectoryInfo? folder = new(startingFolder);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, EngineFileName)))
        {
            folder = folder.Parent;
        }

        return folder?.FullName;
    }
}
