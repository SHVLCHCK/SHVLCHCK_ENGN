// 261228_code
// 261228_documentation
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shvlchck.Editors.Shelf;

/// <summary>What the player says about a new game that also goes into the game's own files.</summary>
/// <param name="Title">The name that players see.</param>
/// <param name="Subtitle">A line below it on the title screen, or an empty text.</param>
/// <param name="Author">Who makes the game.</param>
/// <param name="Version">The game's version, such as 1.0.0.0.</param>
internal sealed partial record GameDetails(string Title, string Subtitle, string Author, string Version)
{
    /// <summary>.NET keeps each part of a version in 16 bits, and does not allow the highest number.</summary>
    private const int HighestVersionPart = 65534;

    private const string DataFolder = "src/data";

    /// <summary>The same rule as for "publisher" in game.json.</summary>
    public static bool IsAuthor(string author)
    {
        return Authors().IsMatch(author);
    }

    /// <summary>The same rule as for "version" in game.json, and for what an export takes.</summary>
    public static bool IsVersion(string version)
    {
        return Versions().IsMatch(version)
            && version.Split('.').All(part => int.TryParse(part, out int number) && number <= HighestVersionPart);
    }

    /// <summary>
    /// Writes the title, the author and the version into the game's game.json, and the title and the subtitle onto its title screen.
    /// Everything else in the two files stays as it is.
    /// </summary>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <returns>A sentence about what the game's letters cannot show, or an empty text.</returns>
    /// <exception cref="IOException">A file cannot be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The system does not allow it.</exception>
    /// <exception cref="JsonException">One of the two files is damaged.</exception>
    public string WriteInto(string gameFolder)
    {
        string data = Path.Combine(gameFolder, DataFolder);
        Change(Path.Combine(data, "game.json"), text =>
        {
            text = SetText(text, Title, "title");
            text = SetText(text, Author, "publisher");
            return SetText(text, Version, "version");
        });

        string menus = Path.Combine(data, "menus.json");

        if (!File.Exists(menus))
        {
            return "";
        }

        HashSet<string> letters = ReadLetters(data, menus);
        bool isTitleShown = CanDraw(letters, Title);
        bool isSubtitleShown = Subtitle.Length == 0 || CanDraw(letters, Subtitle);
        Change(menus, text =>
        {
            text = isTitleShown ? SetText(text, Title, "title", "heading") : text;
            return Subtitle.Length > 0 && isSubtitleShown ? SetText(text, Subtitle, "title", "note") : text;
        });

        return isTitleShown && isSubtitleShown
            ? ""
            : "The game's letters cannot show all of the title or subtitle, so the AI agent has to put them on the title screen.";
    }

    /// <summary>Replaces one text of a JSON document, and keeps the rest as it is.</summary>
    /// <param name="json">The document.</param>
    /// <param name="value">The new text.</param>
    /// <param name="path">The names that lead to it, such as "title" and then "heading".</param>
    /// <returns>The new document, or the old one when it has no text there.</returns>
    internal static string SetText(string json, string value, params string[] path)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        if (FindText(bytes, path) is not (int start, int end))
        {
            return json;
        }

        string quoted = $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(value)}\"";
        return Encoding.UTF8.GetString(bytes, 0, start) + quoted + Encoding.UTF8.GetString(bytes, end, bytes.Length - end);
    }

    /// <returns>Where the text begins and ends, with its quotation marks, or null.</returns>
    private static (int Start, int End)? FindText(byte[] bytes, string[] path)
    {
        Utf8JsonReader reader = new(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip });
        int found = 0;

        while (reader.Read())
        {
            // The names of an object at depth 2 are those of the second step of the path.
            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != found + 1
                || !reader.ValueTextEquals(path[found]))
            {
                continue;
            }

            reader.Read();
            found++;

            if (found == path.Length)
            {
                return reader.TokenType == JsonTokenType.String
                    ? ((int)reader.TokenStartIndex, (int)reader.BytesConsumed)
                    : null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>The letters of the font that the menus use, or none when they cannot be found out.</summary>
    private static HashSet<string> ReadLetters(string dataFolder, string menusPath)
    {
        using JsonDocument menus = JsonDocument.Parse(File.ReadAllText(menusPath));

        if (!menus.RootElement.TryGetProperty("style", out JsonElement style) || !style.TryGetProperty("font", out JsonElement font))
        {
            return [];
        }

        string fontPath = Path.Combine(dataFolder, font.GetString() ?? "");

        if (!File.Exists(fontPath))
        {
            return [];
        }

        using JsonDocument letters = JsonDocument.Parse(File.ReadAllText(fontPath));

        return letters.RootElement.TryGetProperty("characters", out JsonElement characters)
            ? [.. characters.EnumerateObject().Select(character => character.Name)]
            : [];
    }

    private static bool CanDraw(HashSet<string> letters, string text)
    {
        return text.EnumerateRunes().All(letter => letters.Contains(letter.ToString()));
    }

    private static void Change(string path, Func<string, string> change)
    {
        string before = File.ReadAllText(path);
        string after = change(before);

        if (after != before)
        {
            File.WriteAllText(path, after);
        }
    }

    [GeneratedRegex(@"^[\p{L}\p{N}]([\p{L}\p{N} .,&'\-]{0,58}[\p{L}\p{N}])?\z")]
    private static partial Regex Authors();

    [GeneratedRegex(@"^[0-9]+\.[0-9]+\.[0-9]+(\.[0-9]+)?\z")]
    private static partial Regex Versions();
}
