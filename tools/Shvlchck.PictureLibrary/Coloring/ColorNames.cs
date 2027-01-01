// 270101_code
// 270101_documentation
using System.Text;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>Finds the names that people read for the colors of a picture, such as 'Roof' for <c>redRoof</c>.</summary>
internal static class ColorNames
{
    /// <summary>A name with the color in it would be wrong as soon as somebody changes the color.</summary>
    private static readonly HashSet<string> Colors =
    [
        "black", "blue", "brown", "cream", "fair", "gold", "green", "grey", "olive", "purple", "red", "rust", "white", "yellow",
    ];

    /// <summary>Words that say what a thing is made of where people would say what it is.</summary>
    private static readonly Dictionary<string, string> PlainNames = new()
    {
        ["ink"] = "Dark lines",
        ["metal"] = "Metal",
        ["plaster"] = "Walls",
        ["streak"] = "Light parts",
    };

    /// <summary>Gives a name for each color. No two are the same.</summary>
    /// <param name="names">The names in the recipe.</param>
    /// <param name="picture">The name of the picture. An animal has colors that begin with its name, which everybody knows already.</param>
    public static IReadOnlyList<string> Find(IReadOnlyList<string> names, string picture)
    {
        string[] plain = [.. names.Select(name => FindPlainName(name, picture.Split('-')))];
        Dictionary<string, int> counts = plain.CountBy(name => name).ToDictionary();
        Dictionary<string, int> used = [];
        List<string> result = [];

        foreach (string name in plain)
        {
            int number = used[name] = used.GetValueOrDefault(name) + 1;
            result.Add(counts[name] == 1 ? name : $"{name} {number}");
        }

        return result;
    }

    private static string FindPlainName(string name, string[] pictureWords)
    {
        if (PlainNames.TryGetValue(name, out string? plain))
        {
            return plain;
        }

        string[] words = SplitWords(name);
        string[] rest = words.Length > 1 && (Colors.Contains(words[0]) || pictureWords.Contains(words[0])) ? words[1..] : words;
        string text = string.Join(' ', rest);
        return string.Concat(char.ToUpperInvariant(text[0]).ToString(), text.AsSpan(1));
    }

    /// <summary>Takes a name such as <c>redRoof</c> apart where a capital letter begins a word.</summary>
    private static string[] SplitWords(string name)
    {
        StringBuilder text = new();

        foreach (char letter in name)
        {
            if (char.IsUpper(letter) || letter == '-')
            {
                text.Append(' ');
            }

            text.Append(letter == '-' ? ' ' : char.ToLowerInvariant(letter));
        }

        return text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
