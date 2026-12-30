// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>Where a link leads.</summary>
/// <param name="Page">The page of the manual, or null when it leads out of it.</param>
/// <param name="HeadingName">The heading on that page, or null for its top.</param>
/// <param name="Address">The address on the web, or null for a page of the manual, and for a file that is nowhere on the web.</param>
internal sealed record LinkGoal(ManualPage? Page, string? HeadingName, string? Address);

/// <summary>Finds out where the links and pictures of a manual lead, and stops at one that leads nowhere.</summary>
/// <param name="manual">The manual.</param>
/// <param name="engineFolder">The engine's repository, whose files can be read on the web, or null when the manual is somewhere else.</param>
internal sealed class LinkFinder(Manual manual, string? engineFolder)
{
    /// <summary>Finds where a link leads.</summary>
    /// <param name="page">The page that has the link.</param>
    /// <param name="link">The link.</param>
    /// <exception cref="ManualException">Thrown when there is no such page, heading or file.</exception>
    public LinkGoal Find(ManualPage page, LinkText link)
    {
        if (link.Target.StartsWith("https://", StringComparison.Ordinal) || link.Target.StartsWith("http://", StringComparison.Ordinal))
        {
            return new LinkGoal(null, null, link.Target);
        }

        string[] parts = link.Target.Split('#', 2);
        string? headingName = parts.Length > 1 ? parts[1] : null;
        string fullPath = parts[0].Length == 0 ? Path.Combine(manual.Folder, page.FileName) : FindFile(page, parts[0]);

        return manual.FindPage(Path.GetRelativePath(manual.Folder, fullPath).Replace('\\', '/')) is ManualPage goal
            ? new LinkGoal(goal, CheckHeading(page, link, goal, headingName), Address: null)
            : FindOutside(page, link, fullPath, headingName);
    }

    /// <summary>Finds the file of a picture.</summary>
    /// <param name="page">The page that has the picture.</param>
    /// <param name="picture">The picture.</param>
    /// <returns>The full path of the file.</returns>
    /// <exception cref="ManualException">Thrown when there is no such file.</exception>
    public string FindPicture(ManualPage page, PictureText picture)
    {
        string fullPath = FindFile(page, picture.Source);
        return File.Exists(fullPath)
            ? fullPath
            : throw At(page, picture.Line, $"There is no picture '{picture.Source}'. Write the path from this page to the picture.");
    }

    private string? CheckHeading(ManualPage page, LinkText link, ManualPage goal, string? headingName)
    {
        return headingName is null || goal.HeadingNames.Contains(headingName)
            ? headingName
            : throw At(page, link.Line, $"The link leads to '{link.Target}', but {goal.FileName} has no heading with the name '{headingName}'.");
    }

    private LinkGoal FindOutside(ManualPage page, LinkText link, string fullPath, string? headingName)
    {
        bool isFolder = Directory.Exists(fullPath);

        if (!isFolder && !File.Exists(fullPath))
        {
            throw At(page, link.Line, $"The link leads to '{link.Target}', which does not exist. Write the path from this page to the file.");
        }

        string? path = engineFolder is null ? null : Path.GetRelativePath(engineFolder, fullPath).Replace('\\', '/');

        if (path is null || path.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(path))
        {
            return new LinkGoal(null, null, Address: null);
        }

        string heading = headingName is null ? "" : $"#{headingName}";
        return new LinkGoal(null, null, EnginePages.Find(path, isFolder) + heading);
    }

    private string FindFile(ManualPage page, string path)
    {
        string pageFolder = Path.GetDirectoryName(Path.Combine(manual.Folder, page.FileName))!;
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(pageFolder, Uri.UnescapeDataString(path))));
    }

    private ManualException At(ManualPage page, int line, string mistake)
    {
        return ManualException.At(manual.Describe(page), line, mistake);
    }
}
