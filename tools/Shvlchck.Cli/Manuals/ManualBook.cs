// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Cli.Setup;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Manuals;

/// <summary>A finished web page.</summary>
/// <param name="FileName">Its path from the folder with the pages.</param>
/// <param name="Html">The page.</param>
internal sealed record WebPage(string FileName, string Html);

/// <summary>Makes web pages from a manual, either one for each .md file or a single one with everything inside.</summary>
/// <remarks>They need no connection and no JavaScript, and they follow the light or dark look of the player's system.</remarks>
internal static class ManualBook
{
    /// <summary>The folder for the pages, beside <c>man</c>.</summary>
    public const string PagesFolderName = "html";

    /// <summary>Every page that this command made begins like this.</summary>
    public const string NoteStart = "<!-- Made by the manual command";

    private const string Extension = ".html";

    /// <summary>
    /// Says whether GitHub Pages leaves a file out of a website, as it does with everything in <c>.github</c>. A picture from there must be
    /// inside the page that shows it.
    /// </summary>
    /// <param name="path">A path with forward slashes.</param>
    public static bool IsLeftOffTheWebsite(string path)
    {
        return path.Split('/').Contains(".github");
    }

    /// <summary>
    /// Makes one page for each .md file. They use the pictures of the manual where they are, and have inside those that a website would
    /// lack.
    /// </summary>
    /// <param name="manual">The manual.</param>
    /// <param name="workplace">Where it is.</param>
    /// <param name="pagesFolder">The full path of the folder for the pages.</param>
    /// <param name="notes">Gets what the user should know.</param>
    /// <exception cref="ManualException">Thrown when a link or a picture leads nowhere.</exception>
    public static IReadOnlyList<WebPage> CreatePages(Manual manual, Workplace workplace, string pagesFolder, List<string> notes)
    {
        HtmlWriter writer = new(manual, new LinkFinder(manual, workplace.EngineFolder), new SeparatePages(pagesFolder));
        List<WebPage> pages = [.. manual.Pages.Select(page => new WebPage(
            page.Name + Extension,
            Wrap(DescribeFile(manual, page), page.Title, $"<main>\n{writer.Write(page)}</main>")))];
        notes.AddRange(writer.Notes);
        return pages;
    }

    /// <summary>Makes a single page with all pages and pictures inside.</summary>
    /// <param name="manual">The manual.</param>
    /// <param name="workplace">Where it is.</param>
    /// <param name="notes">Gets what the user should know.</param>
    /// <exception cref="ManualException">Thrown when a link or a picture leads nowhere.</exception>
    public static string CreateSingle(Manual manual, Workplace workplace, List<string> notes)
    {
        OnePage places = new();
        HtmlWriter writer = new(manual, new LinkFinder(manual, workplace.EngineFolder), places);
        StringBuilder html = new();
        bool hasSeveral = manual.Pages.Count > 1;
        html.Append(hasSeveral ? $"<main id=\"{OnePage.AllId}\" class=\"book\">\n" : "<main>\n");

        foreach (ManualPage page in manual.Pages)
        {
            html.Append($"<article id=\"{HtmlWriter.Escape(places.GetId(page, null))}\">\n{writer.Write(page)}</article>\n");
        }

        html.Append(hasSeveral ? $"<footer><a href=\"#{OnePage.AllId}\">Show all pages at once</a>, such as to print them.</footer>\n" : "");
        html.Append("</main>");
        notes.AddRange(writer.Notes);
        return Wrap(DescribeFile(manual, manual.Pages[0]), manual.Pages[0].Title, html.ToString());
    }

    /// <summary>Names the file without the folders above the game, which would tell others where it is on this computer.</summary>
    private static string DescribeFile(Manual manual, ManualPage page)
    {
        string programFolder = Path.GetFullPath(Path.Combine(manual.Folder, "..", ".."));
        return Path.GetRelativePath(programFolder, Path.Combine(manual.Folder, page.FileName)).Replace('\\', '/');
    }

    private static string Wrap(string source, string title, string body)
    {
        return $"""
            <!DOCTYPE html>
            {NoteStart} of tools/Shvlchck.Cli from {source}. Do not change this file: change the .md file, and run the command again. -->
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="color-scheme" content="light dark">
            <title>{HtmlWriter.Escape(title)}</title>
            <style>
            {ManualLook.Style}
            </style>
            </head>
            <body>
            {body}
            </body>
            </html>

            """.ReplaceLineEndings("\n");
    }

    /// <summary>Each page is a file of its own, and its headings have the same names as on GitHub.</summary>
    private sealed class SeparatePages(string pagesFolder) : IHtmlPlaces
    {
        public string GetId(ManualPage page, string? headingName)
        {
            return headingName ?? "";
        }

        public string GetAddress(ManualPage from, ManualPage to, string? headingName)
        {
            string file = from == to ? "" : FindWay(from, Path.Combine(pagesFolder, to.Name + Extension));
            string heading = headingName is null ? "" : $"#{headingName}";
            return file.Length + heading.Length > 0 ? file + heading : FindWay(from, Path.Combine(pagesFolder, to.Name + Extension));
        }

        public string GetAddress(ManualPage from, PictureFile picture)
        {
            string way = FindWay(from, picture.FullPath);
            return IsLeftOffTheWebsite(way) ? picture.ToAddress() : way;
        }

        private string FindWay(ManualPage from, string target)
        {
            string folder = Path.GetDirectoryName(Path.Combine(pagesFolder, from.Name))!;
            string way = Path.GetRelativePath(folder, target).Replace('\\', '/');
            return string.Join('/', way.Split('/').Select(Uri.EscapeDataString));
        }
    }

    /// <summary>
    /// All pages are in one file. The headings of the first page have the same names as on GitHub, and those of the others begin with the name
    /// of their page, because two pages can have the same heading.
    /// </summary>
    private sealed class OnePage : IHtmlPlaces
    {
        /// <summary>No page and no heading can have this id, because of the dot.</summary>
        public const string AllId = "all.pages";

        public string GetId(ManualPage page, string? headingName)
        {
            string pageId = page.Name.Replace('/', '.');
            return headingName is null ? pageId : page.FileName == Manual.FirstPageName ? headingName : $"{pageId}.{headingName}";
        }

        public string GetAddress(ManualPage from, ManualPage to, string? headingName)
        {
            return $"#{GetId(to, headingName)}";
        }

        public string GetAddress(ManualPage from, PictureFile picture)
        {
            return picture.ToAddress();
        }
    }
}
