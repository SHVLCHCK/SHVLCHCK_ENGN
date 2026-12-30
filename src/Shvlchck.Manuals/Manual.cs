// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>All pages of a manual: the .md files in a folder <c>docs/man</c>, which always begins with <c>README.md</c>.</summary>
/// <param name="Folder">The full path of the folder.</param>
/// <param name="Pages">The pages. The first one is <c>README.md</c>, and the others follow in the order in which links lead to them.</param>
internal sealed record Manual(string Folder, IReadOnlyList<ManualPage> Pages)
{
    public const string FirstPageName = "README.md";

    /// <summary>Finds the folder of the manual of a game, an editor or the engine.</summary>
    /// <param name="programFolder">The folder that holds <c>docs</c>.</param>
    public static string FindFolder(string programFolder)
    {
        return Path.Combine(Path.GetFullPath(programFolder), "docs", "man");
    }

    /// <summary>Whether there is a manual.</summary>
    /// <param name="folder">The result of <see cref="FindFolder"/>.</param>
    public static bool Exists(string folder)
    {
        return File.Exists(Path.Combine(folder, FirstPageName));
    }

    /// <summary>Reads all pages.</summary>
    /// <param name="folder">The result of <see cref="FindFolder"/>.</param>
    /// <exception cref="ManualException">Thrown when there is no manual, or a page has something that manuals do not use.</exception>
    public static Manual Read(string folder)
    {
        if (!Exists(folder))
        {
            throw new ManualException($"There is no manual: '{Path.Combine(folder, FirstPageName)}' does not exist. Every manual begins with it.");
        }

        Dictionary<string, ManualPage> pages = Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories)
            .Select(path => ReadPage(folder, path))
            .OrderBy(page => page.FileName, StringComparer.Ordinal)
            .ToDictionary(page => page.FileName);
        return new Manual(folder, PutInOrder(pages));
    }

    /// <summary>Finds a page by its path from the folder, or gives null.</summary>
    public ManualPage? FindPage(string fileName)
    {
        return Pages.FirstOrDefault(page => page.FileName == fileName);
    }

    /// <summary>Gives the path of a file as messages name it.</summary>
    public string Describe(ManualPage page)
    {
        return DescribeFile(Path.Combine(Folder, page.FileName));
    }

    /// <summary>Reads one page.</summary>
    /// <param name="fileName">Its path from the folder, with / between folders.</param>
    /// <param name="describedFile">The path that messages name.</param>
    /// <param name="source">The text of the file.</param>
    /// <exception cref="ManualException">Thrown when it has something that manuals do not use.</exception>
    public static ManualPage ReadPage(string fileName, string describedFile, string source)
    {
        IReadOnlyList<MarkdownBlock> blocks = new MarkdownReader(describedFile).Read(source);
        string title = FindTitle(blocks) ?? Path.GetFileNameWithoutExtension(fileName).Replace('-', ' ');
        return new ManualPage(fileName, title, blocks) { Source = source };
    }

    private static string DescribeFile(string path)
    {
        return Path.GetRelativePath(Directory.GetCurrentDirectory(), path).Replace('\\', '/');
    }

    private static ManualPage ReadPage(string folder, string path)
    {
        return ReadPage(Path.GetRelativePath(folder, path).Replace('\\', '/'), DescribeFile(path), File.ReadAllText(path));
    }

    /// <summary>The first large heading, or what the picture at the top shows.</summary>
    private static string? FindTitle(IReadOnlyList<MarkdownBlock> blocks)
    {
        HeadingBlock? heading = MarkdownWalk.FindBlocks(blocks).OfType<HeadingBlock>().FirstOrDefault(heading => heading.Level == 1);
        return heading is not null
            ? MarkdownTextReader.GetWords(heading.Texts)
            : MarkdownWalk.FindTexts(blocks.OfType<CenteredBlock>()).OfType<PictureText>().FirstOrDefault()?.Description;
    }

    private static List<ManualPage> PutInOrder(Dictionary<string, ManualPage> pages)
    {
        List<ManualPage> ordered = [pages[FirstPageName]];

        // The list grows while it is read, so the pages that a page leads to come after those that were found before.
        for (int index = 0; index < ordered.Count; index++)
        {
            ordered.AddRange(ordered[index].LinkTargets
                .Select(target => target.Split('#')[0])
                .Distinct()
                .Select(pages.GetValueOrDefault)
                .OfType<ManualPage>()
                .Where(page => !ordered.Contains(page))
                .ToList());
        }

        return [.. ordered, .. pages.Values.Where(page => !ordered.Contains(page))];
    }
}
