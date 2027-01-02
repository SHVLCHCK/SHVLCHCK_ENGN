// 270101_code
// 261230_documentation
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests.Manuals;

/// <summary>
/// Checks the website of the manuals. GitHub Pages publishes the files of the repository as they are, from its first folder. Unlike Windows,
/// it tells large and small letters in names apart, and it has no files that git ignores, and it leaves out the folder <c>.github</c>.
/// </summary>
public sealed partial class WebsiteTests
{
    private const string FirstPage = "index.html";

    private static readonly string Repository = SavedSchema.FindRepository();

    [Fact]
    public void GitHubPublishesEveryFileAsItIs()
    {
        // Without this file GitHub changes pages before it publishes them, and leaves out some folders.
        Assert.True(File.Exists(Path.Combine(Repository, ".nojekyll")), "The repository needs the empty file .nojekyll.");
    }

    [Fact]
    public void EveryLinkAndPictureOfTheWebsiteLeadsToAFile()
    {
        HashSet<string> published = ListPublishedFiles();
        Assert.Contains(FirstPage, published);
        Queue<string> waiting = new([FirstPage]);
        HashSet<string> visited = [FirstPage];
        Dictionary<string, string> pages = [];
        List<string> mistakes = [];

        while (waiting.TryDequeue(out string? page))
        {
            foreach (string link in FindLinks(Read(pages, page)))
            {
                if (link.StartsWith("data:", StringComparison.Ordinal) || Uri.TryCreate(link, UriKind.Absolute, out _) && !link.StartsWith('/'))
                {
                    continue;
                }

                string[] parts = link.Split('#', 2);
                string? target = parts[0].Length == 0 ? page : Follow(page, parts[0]);

                if (target is null || !published.Contains(target))
                {
                    mistakes.Add($"{page} leads to '{link}', and the website has no such file.");
                    continue;
                }

                if (!target.EndsWith(".html", StringComparison.Ordinal))
                {
                    continue;
                }

                if (parts.Length == 2 && !Read(pages, target).Contains($"id=\"{Uri.UnescapeDataString(parts[1])}\"", StringComparison.Ordinal))
                {
                    mistakes.Add($"{page} leads to '{link}', and that page has no such heading.");
                }

                if (visited.Add(target))
                {
                    waiting.Enqueue(target);
                }
            }
        }

        Assert.True(mistakes.Count == 0, string.Join('\n', mistakes));
        Assert.Contains("editors/SFXEDTR/docs/html/README.html", visited);
        Assert.Contains("editors/IMGEDTR/docs/html/README.html", visited);
        Assert.Contains("editors/Shelf/docs/html/README.html", visited);
    }

    [Fact]
    public void TheReadmeLeadsToPagesThatTheWebsiteHas()
    {
        HashSet<string> published = ListPublishedFiles();

        List<string> paths =
        [
            .. LinkToWebsite().Matches(File.ReadAllText(Path.Combine(Repository, "README.md"))).Select(match => match.Groups["path"].Value),
        ];

        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.Contains(path, published));
    }

    /// <summary>Lists what a commit of the whole folder would have, with the names as git stores them.</summary>
    private static HashSet<string> ListPublishedFiles()
    {
        ProcessStartInfo start = new("git", ["ls-files", "-z", "--cached", "--others", "--exclude-standard"])
        {
            WorkingDirectory = Repository,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };

        using (Process git = Process.Start(start)!)
        {
            string output = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            Assert.Equal(0, git.ExitCode);

            // A file that was deleted and not yet staged is still in the list.
            return
            [
                .. output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Where(path => !path.StartsWith(".github/", StringComparison.Ordinal) && File.Exists(Path.Combine(Repository, path))),
            ];
        }
    }

    private static string Read(Dictionary<string, string> pages, string page)
    {
        if (!pages.TryGetValue(page, out string? html))
        {
            html = File.ReadAllText(Path.Combine(Repository, page));
            pages.Add(page, html);
        }

        return html;
    }

    private static IEnumerable<string> FindLinks(string html)
    {
        // Code in a manual can show a tag, and its quotes are written as &quot; there, so it is not found.
        return LinkInPage().Matches(html).Select(match => WebUtility.HtmlDecode(match.Groups["link"].Value));
    }

    /// <summary>Gives the file that a link leads to, or null when it leads out of the website.</summary>
    private static string? Follow(string page, string link)
    {
        // The website is in a folder of its domain, so a link that starts at the domain misses it.
        if (link.StartsWith('/'))
        {
            return null;
        }

        Uri root = new("https://website.invalid/root/");
        Uri target = new(new Uri(root, page), link);
        return root.IsBaseOf(target) ? Uri.UnescapeDataString(root.MakeRelativeUri(target).ToString()) : null;
    }

    [GeneratedRegex("""(?:\s(?:href|src)=|content="0; url=)"?(?<link>(?<=")[^"]*)""")]
    private static partial Regex LinkInPage();

    [GeneratedRegex("""\]\(https://shvlchck\.github\.io/SHVLCHCK_ENGN/(?<path>[^)#]+)""")]
    private static partial Regex LinkToWebsite();
}
