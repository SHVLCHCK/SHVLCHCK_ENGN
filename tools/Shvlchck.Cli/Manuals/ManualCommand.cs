// 270101_code
// 270101_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Manuals;

/// <summary>Makes web pages from the manual of a game, an editor or the engine.</summary>
internal sealed class ManualCommand(TextWriter output, TextWriter errors)
{
    /// <summary>
    /// Writes one page for each .md file into <c>docs/html</c>, beside <c>docs/man</c>. In the engine's repository it also writes the start
    /// page, which links to the pages of every manual.
    /// </summary>
    /// <param name="programFolder">The folder that holds <c>docs</c>.</param>
    public int WritePages(string programFolder)
    {
        return Run(programFolder, (manual, workplace, notes) =>
        {
            string folder = Path.Combine(Path.GetDirectoryName(manual.Folder)!, ManualBook.PagesFolderName);
            IReadOnlyList<WebPage> pages = ManualBook.CreatePages(manual, workplace, folder, notes);

            // The start page links only to manuals with this folder, so a new one needs it first.
            Directory.CreateDirectory(folder);
            string? startPage = File.Exists(Path.Combine(workplace.EngineFolder, StartPage.TextsPath)) && workplace.OutsideGameFolder is null
                ? StartPage.Create(workplace.EngineFolder)
                : null;
            DeleteOldPages(folder, pages);

            foreach (WebPage page in pages)
            {
                string path = Path.Combine(folder, page.FileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, page.Html);
            }

            if (startPage is not null)
            {
                File.WriteAllText(Path.Combine(workplace.EngineFolder, StartPage.PagePath), startPage);
                notes.Add($"Made {StartPage.PagePath}, which links to all manuals.");
            }

            return $"Made {pages.Count} {(pages.Count == 1 ? "page" : "pages")} in {folder.Replace('\\', '/')}. Begin with README.html.";
        });
    }

    /// <summary>Writes a single page with all pages and pictures inside.</summary>
    /// <param name="programFolder">The folder that holds <c>docs</c>.</param>
    /// <param name="htmlPath">Where to save it.</param>
    public int WriteSingle(string programFolder, string htmlPath)
    {
        return Run(programFolder, (manual, workplace, notes) =>
        {
            if (!string.Equals(Path.GetExtension(htmlPath), ".html", StringComparison.OrdinalIgnoreCase))
            {
                throw new ManualException($"'{htmlPath}' must end with .html, or a browser would not open it.");
            }

            string fullPath = Path.GetFullPath(htmlPath);
            string html = ManualBook.CreateSingle(manual, workplace, notes);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, html);
            return $"Made {fullPath.Replace('\\', '/')} ({new FileInfo(fullPath).Length / 1_000_000.0:0.0} MB)";
        });
    }

    private int Run(string programFolder, Func<Manual, Workplace, List<string>, string> write)
    {
        try
        {
            string folder = Manual.FindFolder(programFolder);
            Manual manual = Manual.Read(folder);
            List<string> notes = [];
            string result = write(manual, Workplace.FindFrom(folder), notes);
            notes.ForEach(output.WriteLine);
            output.WriteLine(result);
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception is ManualException or SetupException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"No pages were made. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    /// <summary>Deletes pages whose .md file is gone. A file that this command did not make stays.</summary>
    private static void DeleteOldPages(string folder, IReadOnlyList<WebPage> pages)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        HashSet<string> kept = [.. pages.Select(page => Path.GetFullPath(Path.Combine(folder, page.FileName)))];

        foreach (string path in Directory.EnumerateFiles(folder, "*.html", SearchOption.AllDirectories).Where(path => !kept.Contains(path)))
        {
            if (File.ReadLines(path).Take(2).Any(line => line.StartsWith(ManualBook.NoteStart, StringComparison.Ordinal)))
            {
                File.Delete(path);
            }
        }
    }
}
