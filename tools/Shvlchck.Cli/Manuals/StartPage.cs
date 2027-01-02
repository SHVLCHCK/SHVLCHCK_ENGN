// 270101_code
// 270101_documentation
using System.Text;
using System.Text.RegularExpressions;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Manuals;

/// <summary>
/// Makes <c>docs/index.html</c> of the engine's repository: one page that links to the web pages of every manual there. It is made from the
/// manuals that exist, so a new manual or page appears by itself.
/// </summary>
internal static partial class StartPage
{
    /// <summary>The file with the sentences of the page, from the engine's folder. Without it there is no start page.</summary>
    public const string TextsPath = "docs/index.json";

    /// <summary>Where the page is, from the engine's folder.</summary>
    public const string PagePath = "docs/index.html";

    private const string Logo = ".github/logo/SHVLCHCK-Logo-Small.png";

    /// <summary>Makes the page.</summary>
    /// <param name="engineFolder">The engine's repository.</param>
    /// <exception cref="ManualException">Thrown when a manual or <c>docs/index.json</c> has a mistake.</exception>
    public static string Create(string engineFolder)
    {
        StartPageTexts texts = StartPageTexts.Read(Path.Combine(engineFolder, TextsPath));
        StringBuilder body = new();
        WriteTop(body, engineFolder, texts);
        WriteEngine(body, engineFolder, texts);
        WriteEditors(body, engineFolder, texts);
        WriteGames(body, engineFolder, texts);
        return $"""
            <!DOCTYPE html>
            {ManualBook.NoteStart} of tools/Shvlchck.Cli from the manuals and {TextsPath}. Do not change this file: change those, and run the command again. -->
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="color-scheme" content="light dark">
            <title>SHVLCHCK {Escape(texts.Title)}</title>
            <style>
            {StartPageLook.Style}
            </style>
            </head>
            <body>
            <main>
            {body}<footer><a href="{EnginePages.Find("README.md", isFolder: false)}">{Escape(texts.RepositoryLink)}</a></footer>
            </main>
            </body>
            </html>

            """.ReplaceLineEndings("\n");
    }

    private static void WriteTop(StringBuilder body, string engineFolder, StartPageTexts texts)
    {
        body.Append($"<header>\n{Picture(engineFolder, Logo, "SHVLCHCK")}\n<h1>{Escape(texts.Title)}</h1>\n<p>{Escape(texts.Intro)}</p>\n</header>\n");
        body.Append($"<h2>{Escape(texts.StartHeading)}</h2>\n<ul class=\"grid start\">\n");

        foreach (StartLink start in texts.Start)
        {
            string address = FindWay(engineFolder, FindPage(start.Manual, ReadManual(engineFolder, start.Manual).Pages[0]));
            body.Append(Card(address, start.Title, start.About));
        }

        body.Append("</ul>\n");
    }

    private static void WriteEngine(StringBuilder body, string engineFolder, StartPageTexts texts)
    {
        Manual manual = ReadManual(engineFolder, ".");
        body.Append(Heading(FindWay(engineFolder, FindPage(".", manual.Pages[0])), texts.EngineHeading));
        body.Append("<ul class=\"grid\">\n");

        foreach (ManualPage page in manual.Pages.Skip(1))
        {
            body.Append(Card(FindWay(engineFolder, FindPage(".", page)), page.Title, texts.EnginePages.GetValueOrDefault(page.Name, "")));
        }

        body.Append("</ul>\n");
    }

    /// <summary>
    /// An editor whose only page is one of the large links at the top needs no part of its own. One that is still being built has a manual but no
    /// web pages yet, so no link could lead to it.
    /// </summary>
    private static void WriteEditors(StringBuilder body, string engineFolder, StartPageTexts texts)
    {
        string editors = Path.Combine(engineFolder, "editors");

        if (!Directory.Exists(editors))
        {
            return;
        }

        foreach (string name in Directory.GetDirectories(editors).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal))
        {
            string program = $"editors/{name}";

            if (!Manual.Exists(Manual.FindFolder(Path.Combine(engineFolder, program))) || !HasWebPages(engineFolder, program))
            {
                continue;
            }

            Manual manual = ReadManual(engineFolder, program);

            if (manual.Pages.Count > 1 || texts.Start.All(start => start.Manual != program))
            {
                WriteEditor(body, engineFolder, texts, name, manual);
            }
        }
    }

    private static bool HasWebPages(string engineFolder, string program)
    {
        return Directory.Exists(Path.Combine(engineFolder, program, "docs", ManualBook.PagesFolderName));
    }

    private static void WriteEditor(StringBuilder body, string engineFolder, StartPageTexts texts, string name, Manual manual)
    {
        string program = $"editors/{name}";
        string first = FindWay(engineFolder, FindPage(program, manual.Pages[0]));
        body.Append(Heading(first, texts.EditorHeadings.GetValueOrDefault(name, manual.Pages[0].Title)));
        body.Append("<div class=\"editor\">\n");

        if (FindCartridge(engineFolder, program) is string cartridge)
        {
            body.Append($"<a href=\"{first}\">{Picture(engineFolder, cartridge, name)}</a>\n");
        }

        body.Append("<div>\n");

        foreach ((string heading, List<(string Words, ManualPage Page)> pages) in FindGroups(manual, texts.MorePagesHeading))
        {
            body.Append($"<section>\n<h3>{Escape(heading)}</h3>\n<ul>\n");

            foreach ((string words, ManualPage page) in pages)
            {
                body.Append($"<li><a href=\"{FindWay(engineFolder, FindPage(program, page))}\">{Escape(words)}</a></li>\n");
            }

            body.Append("</ul>\n</section>\n");
        }

        body.Append("</div>\n</div>\n");
    }

    /// <summary>
    /// Sorts the pages as the first page of the manual does: by its headings, in the order of the lists and tables below them. Pages that
    /// are in none of them come last.
    /// </summary>
    private static IEnumerable<(string Heading, List<(string Words, ManualPage Page)> Pages)> FindGroups(Manual manual, string morePagesHeading)
    {
        List<(string Heading, List<(string Words, ManualPage Page)> Pages)> groups = [];

        foreach (MarkdownBlock block in manual.Pages[0].Blocks)
        {
            if (block is HeadingBlock { Level: 2 } heading)
            {
                groups.Add((MarkdownTextReader.GetWords(heading.Texts), []));
                continue;
            }

            if (groups.Count == 0)
            {
                continue;
            }

            IEnumerable<IEnumerable<MarkdownText>> entries = block switch
            {
                ListBlock list => list.Points.Select(point => MarkdownWalk.FindTexts(point)),
                TableBlock table => table.Rows.Select(row => row[0].AsEnumerable()),
                _ => [],
            };

            foreach (LinkText link in entries.Select(entry => entry.OfType<LinkText>().FirstOrDefault()).OfType<LinkText>())
            {
                if (manual.FindPage(link.Target.Split('#')[0]) is ManualPage page && page != manual.Pages[0])
                {
                    groups[^1].Pages.Add((MarkdownTextReader.GetWords(link.Texts), page));
                }
            }
        }

        HashSet<ManualPage> grouped = [.. groups.SelectMany(group => group.Pages).Select(entry => entry.Page)];
        List<(string Words, ManualPage Page)> others = [.. manual.Pages.Skip(1).Where(page => !grouped.Contains(page)).Select(page => (page.Title, page))];
        groups.Add((morePagesHeading, others));
        return groups.Where(group => group.Pages.Count > 0);
    }

    /// <summary>The games that the list of games shows. Their manuals have no web pages here, so the links lead to GitHub.</summary>
    private static void WriteGames(StringBuilder body, string engineFolder, StartPageTexts texts)
    {
        string list = Path.Combine(engineFolder, "games", "README.md");

        if (!File.Exists(list))
        {
            return;
        }

        body.Append($"<h2>{Escape(texts.GamesHeading)}</h2>\n<p>{Escape(texts.GamesNote)}</p>\n<ul class=\"games\">\n");

        foreach (Match game in GameInTheList().Matches(File.ReadAllText(list)))
        {
            string folder = $"games/{game.Groups["folder"].Value}";
            string name = game.Groups["name"].Value;
            string address = EnginePages.Find($"{folder}/docs/man/{Manual.FirstPageName}", isFolder: false);
            string picture = Picture(engineFolder, $"{folder}/img/{game.Groups["picture"].Value}", "");
            body.Append($"<li><a href=\"{address}\">{picture}<span>{Escape(name)}</span></a></li>\n");
        }

        body.Append("</ul>\n");
    }

    private static Manual ReadManual(string engineFolder, string program)
    {
        return Manual.Read(Manual.FindFolder(Path.Combine(engineFolder, program)));
    }

    /// <summary>Gives the path of the web page of a page of a manual, from the engine's folder.</summary>
    private static string FindPage(string program, ManualPage page)
    {
        string prefix = program == "." ? "" : $"{program}/";
        return $"{prefix}docs/{ManualBook.PagesFolderName}/{page.Name}.html";
    }

    /// <summary>Gives the address of a file of the repository, as the page in <c>docs</c> needs it.</summary>
    private static string FindWay(string engineFolder, string path)
    {
        string way = Path.GetRelativePath(Path.Combine(engineFolder, "docs"), Path.Combine(engineFolder, path)).Replace('\\', '/');
        return string.Join('/', way.Split('/').Select(Uri.EscapeDataString));
    }

    private static string? FindCartridge(string engineFolder, string program)
    {
        string folder = Path.Combine(engineFolder, program, "img");
        string? picture = Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*-Cartridge.png").Order(StringComparer.Ordinal).FirstOrDefault() : null;
        return picture is null ? null : $"{program}/img/{Path.GetFileName(picture)}";
    }

    private static string Picture(string engineFolder, string path, string description)
    {
        string fullPath = Path.Combine(engineFolder, path);
        PictureFile file = (File.Exists(fullPath) ? PictureFile.Read(fullPath) : null)
            ?? throw new ManualException($"The start page needs the picture '{path}', and there is none.");
        string address = ManualBook.IsLeftOffTheWebsite(path) ? file.ToAddress() : FindWay(engineFolder, path);
        return $"<img src=\"{address}\" alt=\"{Escape(description)}\" width=\"{file.Width}\" height=\"{file.Height}\">";
    }

    private static string Heading(string address, string words)
    {
        return $"<h2><a href=\"{address}\">{Escape(words)}</a></h2>\n";
    }

    private static string Card(string address, string title, string about)
    {
        string sentence = about.Length > 0 ? $"<span>{Escape(about)}</span>" : "";
        return $"<li><a class=\"card\" href=\"{address}\"><strong>{Escape(title)}</strong>{sentence}</a></li>\n";
    }

    private static string Escape(string text)
    {
        return HtmlWriter.Escape(text);
    }

    [GeneratedRegex("""<img src="(?<folder>[\w./-]+)/img/(?<picture>[\w.-]+)" alt="(?<name>[^"]*)""")]
    private static partial Regex GameInTheList();
}
