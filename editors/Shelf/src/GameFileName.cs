// 261228_code
// 261228_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.Editors.Shelf;

/// <summary>Makes the name of a game's folder and program from its title.</summary>
internal static class GameFileName
{
    /// <summary>A name starts with a letter, so this goes before a title that starts with a digit.</summary>
    private const string BeforeDigit = "My";

    /// <summary>
    /// Joins the words of a title, each with a capital letter, such as MyGreatGame for "My Great Game!". Accents are left off, and so is
    /// everything that is not one of the letters A to Z or a digit.
    /// </summary>
    /// <returns>The name, or an empty text when the title has no such letter or digit.</returns>
    public static string FromTitle(string title)
    {
        StringBuilder name = new();
        bool startsWord = true;

        // Taken apart, a letter with an accent is the plain letter followed by a mark.
        foreach (char character in title.Replace("ß", "ss", StringComparison.Ordinal).Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                name.Append(startsWord ? char.ToUpperInvariant(character) : character);
                startsWord = false;
            }
            else if (!IsInsideWord(character))
            {
                startsWord = true;
            }
        }

        if (name.Length > 0 && char.IsAsciiDigit(name[0]))
        {
            name.Insert(0, BeforeDigit);
        }

        return name.ToString();
    }

    /// <summary>"Rob's Run" has two words and not three.</summary>
    private static bool IsInsideWord(char character)
    {
        return character is '\'' or '’' || CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark;
    }
}
