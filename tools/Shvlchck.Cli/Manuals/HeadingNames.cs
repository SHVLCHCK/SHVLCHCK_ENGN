// 261229_code
// 261229_documentation
using System.Text;

namespace Shvlchck.Cli.Manuals;

/// <summary>Gives the headings of one page the names that they have on GitHub, so that the same links work.</summary>
internal sealed class HeadingNames
{
    private readonly HashSet<string> used = [];

    /// <summary>Names the next heading of the page. A second heading with the same words gets a number.</summary>
    /// <param name="heading">What players read, without stars or backticks.</param>
    public string Add(string heading)
    {
        string name = Simplify(heading);
        string free = name;

        for (int number = 1; !used.Add(free); number++)
        {
            free = $"{name}-{number}";
        }

        return free;
    }

    /// <summary>GitHub keeps letters of all languages, digits, hyphens and underscores, and makes a hyphen of each space.</summary>
    private static string Simplify(string heading)
    {
        StringBuilder name = new();

        foreach (Rune letter in heading.Trim().ToLowerInvariant().EnumerateRunes())
        {
            if (letter.Value == ' ')
            {
                name.Append('-');
            }
            else if (Rune.IsLetterOrDigit(letter) || letter.Value is '-' or '_')
            {
                name.Append(letter);
            }
        }

        return name.ToString();
    }
}
