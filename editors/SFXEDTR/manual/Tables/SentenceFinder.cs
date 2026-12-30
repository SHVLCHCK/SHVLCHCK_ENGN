// 261229_code
// 261229_documentation
using System.Text;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Finds the sentences that a C# file can show, so that no message is missing in the manual.</summary>
/// <remarks>It knows only the kinds of texts that this repository uses for messages: "", $"" and those joined with +.</remarks>
internal sealed class SentenceFinder
{
    /// <summary>What stands for a word that is known only when the message is shown.</summary>
    public const string Unknown = "…";

    private const int LeastWords = 4;

    private readonly string code;
    private readonly List<string> sentences = [];
    private readonly StringBuilder current = new();
    private int place;
    private bool isJoining;

    private SentenceFinder(string code)
    {
        this.code = code;
    }

    /// <summary>Finds every text that has some words and ends like a sentence, in the order of the file.</summary>
    public static IReadOnlyList<string> Find(string code)
    {
        SentenceFinder finder = new(code);
        finder.ReadAll();
        return [.. finder.sentences.Where(IsSentence).Distinct()];
    }

    private static bool IsSentence(string text)
    {
        return text[^1] is '.' or '?' or '…' && text.Split(' ').Length >= LeastWords;
    }

    private void ReadAll()
    {
        while (place < code.Length)
        {
            if (code.AsSpan(place).StartsWith("//", StringComparison.Ordinal))
            {
                SkipLine();
            }
            else if (code[place] == '\'')
            {
                SkipLetter();
            }
            else if (code[place] == '"')
            {
                place++;
                Join(ReadText(hasHoles: false));
            }
            else if (code.AsSpan(place).StartsWith("$\"", StringComparison.Ordinal))
            {
                place += 2;
                Join(ReadText(hasHoles: true));
            }
            else
            {
                ReadOther();
            }
        }

        Finish();
    }

    private void ReadOther()
    {
        char letter = code[place++];

        if (letter == '+')
        {
            isJoining = true;
        }
        else if (!char.IsWhiteSpace(letter))
        {
            Finish();
        }
    }

    private void SkipLine()
    {
        int end = code.IndexOf('\n', place);
        place = end < 0 ? code.Length : end;
    }

    private void SkipLetter()
    {
        place += code[place + 1] == '\\' ? 4 : 3;
        Finish();
    }

    private void Join(string text)
    {
        if (!isJoining)
        {
            Finish();
        }

        current.Append(text);
        isJoining = false;
    }

    private void Finish()
    {
        if (current.Length > 0)
        {
            sentences.Add(current.ToString());
            current.Clear();
        }

        isJoining = false;
    }

    /// <summary>Reads up to the closing quotation mark.</summary>
    private string ReadText(bool hasHoles)
    {
        StringBuilder text = new();

        while (code[place] != '"')
        {
            if (code[place] == '\\')
            {
                text.Append(code[place + 1] == 'n' ? ' ' : code[place + 1]);
                place += 2;
            }
            else if (hasHoles && code[place] is '{' && code[place + 1] != '{')
            {
                SkipHole();
                text.Append(Unknown);
            }
            else
            {
                place += hasHoles && code[place] is '{' or '}' ? 1 : 0;
                text.Append(code[place++]);
            }
        }

        place++;
        return text.ToString();
    }

    /// <summary>Skips what is between { and }, which can have texts of its own.</summary>
    private void SkipHole()
    {
        int depth = 0;

        do
        {
            char letter = code[place++];

            if (letter == '"')
            {
                bool hasHoles = code[place - 2] == '$';
                ReadText(hasHoles);
            }
            else if (letter == '\'')
            {
                place += code[place] == '\\' ? 3 : 2;
            }
            else
            {
                depth += letter == '{' ? 1 : letter == '}' ? -1 : 0;
            }
        }
        while (depth > 0);
    }
}
