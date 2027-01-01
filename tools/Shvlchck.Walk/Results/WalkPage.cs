// 270101_code
// 270101_documentation
using System.Net;
using System.Text;
using Shvlchck.Graphics;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Results;

/// <summary>Writes a page with a picture of every stop. Everything is inside one file, so it opens without the internet.</summary>
internal static class WalkPage
{
    /// <summary>The pictures on the page are smaller than the window, so that the file stays small enough to send.</summary>
    private const int PictureWidth = 640;

    private const string Style = """
        :root { color-scheme: light dark; --page: #f6f7fa; --card: #fff; --text: #1c2230; --soft: #5b6478; --bad: #c62f2f; --good: #1d7f4e; }
        @media (prefers-color-scheme: dark) {
          :root { --page: #10141f; --card: #1b2130; --text: #eef1f8; --soft: #a5aec4; --bad: #ff7b72; --good: #5fd39a; }
        }
        body { margin: 0 auto; max-width: 1500px; padding: 24px; background: var(--page); color: var(--text); font: 16px/1.45 system-ui, sans-serif; }
        h1, h2, h3, p { margin: 0 0 8px; }
        h2 { margin-top: 32px; }
        a { color: inherit; }
        .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(100%, 380px), 1fr)); gap: 16px; }
        article { background: var(--card); border-radius: 10px; padding: 14px; border: 2px solid transparent; }
        article.bad { border-color: var(--bad); }
        img { width: 100%; display: block; border-radius: 6px; margin-bottom: 8px; }
        .soft { color: var(--soft); font-size: 14px; }
        .mark { font-weight: 600; color: var(--good); }
        .bad .mark, li { color: var(--bad); }
        """;

    /// <summary>Writes the page.</summary>
    /// <param name="games">The games with their visits.</param>
    /// <param name="duration">How long the walk took.</param>
    public static string Write(IReadOnlyList<(string Name, IReadOnlyList<CheckedVisit> Visits)> games, TimeSpan duration)
    {
        CheckedVisit[] all = [.. games.SelectMany(game => game.Visits)];
        CheckedVisit[] bad = [.. all.Where(visit => !visit.IsGood)];
        StringBuilder page = new();
        page.AppendLine("<!DOCTYPE html>").AppendLine("<html lang=\"en\">").AppendLine("<head>").AppendLine("<meta charset=\"utf-8\">");
        page.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">").AppendLine("<title>The walk through the games</title>");
        page.AppendLine($"<style>\n{Style}\n</style>").AppendLine("</head>").AppendLine("<body>").AppendLine("<h1>The walk through the games</h1>");
        page.AppendLine($"<p>{all.Length} stops in {duration.TotalSeconds:0} seconds. {(bad.Length == 0 ? "All are as good as before." : $"{bad.Length} are not as before:")}</p>");

        if (bad.Length > 0)
        {
            string links = string.Concat(bad.Select(visit => $"<li><a href=\"#{visit.Visit.Stop.Name}\">{Encode(visit.Visit.Stop.Title)}</a></li>"));
            page.AppendLine($"<ul>{links}</ul>");
        }

        foreach ((string name, IReadOnlyList<CheckedVisit> visits) in games)
        {
            page.AppendLine($"<h2>{Encode(name)}</h2>").AppendLine("<div class=\"grid\">");

            foreach (CheckedVisit visit in visits)
            {
                WriteStop(page, visit);
            }

            page.AppendLine("</div>");
        }

        return page.AppendLine("</body>").AppendLine("</html>").ToString();
    }

    private static void WriteStop(StringBuilder page, CheckedVisit one)
    {
        Stop stop = one.Visit.Stop;
        page.AppendLine($"<article id=\"{stop.Name}\"{(one.IsGood ? "" : " class=\"bad\"")}>");
        WritePicture(page, one.Visit.Picture, $"{stop.Title} in this walk");
        page.AppendLine($"<h3>{Encode(stop.Title)}</h3>");
        page.AppendLine($"<p>{Encode(stop.Says)}</p>");

        if (stop.Parts.Count > 0)
        {
            page.AppendLine($"<p class=\"soft\">Shows: {Encode(string.Join(", ", stop.Parts))}</p>");
        }

        string pressed = string.Join(", ", one.Visit.Deeds.Where(deed => deed.Control.Length > 0));
        page.AppendLine($"<p class=\"soft\">Played with the {stop.Manner.ToString().ToLowerInvariant()}. Pressed: {Encode(pressed.Length > 0 ? pressed : "nothing")}</p>");

        // A mark in words also reaches people who do not see the color.
        page.AppendLine($"<p class=\"mark\">{(one.IsGood ? "✓ As before" : "✗ Not as before")}</p>");

        if (!one.IsGood)
        {
            page.AppendLine($"<ul>{string.Concat(one.Problems.Select(problem => $"<li>{Encode(problem)}</li>"))}</ul>");

            if (one.Good is not null)
            {
                page.AppendLine("<p class=\"soft\">The last good picture:</p>");
                WritePicture(page, one.Good.Picture, $"{stop.Title} in the last good walk");
            }
        }

        page.AppendLine("</article>");
    }

    private static void WritePicture(StringBuilder page, Image? picture, string description)
    {
        if (picture is not null)
        {
            string data = Convert.ToBase64String(SmallPicture.Shrink(picture, PictureWidth).ToPng());
            page.AppendLine($"<img src=\"data:image/png;base64,{data}\" alt=\"{Encode(description)}\">");
        }
    }

    private static string Encode(string text)
    {
        return WebUtility.HtmlEncode(text);
    }
}
