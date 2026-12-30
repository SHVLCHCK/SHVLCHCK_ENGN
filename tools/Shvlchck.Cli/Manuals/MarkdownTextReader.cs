// 261229_code
// 261229_documentation
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.Manuals;

/// <summary>Reads what is inside a line of Markdown: bold words, code, links and pictures.</summary>
/// <remarks>
/// It knows what the manuals use and nothing else. For everything that GitHub would show in another way than this reader, it stops with a
/// message, so that nothing is ever lost without anybody noticing.
/// </remarks>
/// <param name="file">The name of the file, for messages.</param>
internal sealed partial class MarkdownTextReader(string file)
{
    /// <summary>What GitHub gives a meaning, but manuals do not use.</summary>
    private static readonly (Regex Unknown, string Mistake)[] UnknownThings =
    [
        (HtmlTag(), "is HTML, which manuals have only in the centered block at the top of a page. Write it as Markdown, or put it in backticks "
            + "if players should read it."),
        (Entity(), "is a code for a character. Write the character itself."),
        (Struck(), "crosses words out, which manuals do not do. Remove it."),
        (Footnote(), "is a footnote, which manuals do not have. Write it into the text."),
        (LinkByName(), "is a link whose address is somewhere else on the page. Write the address right behind it, in ( )."),
        (HardBreak(), "breaks a line inside a paragraph. Put an empty line between two paragraphs, or make a list."),
    ];

    /// <summary>What can stand behind a backslash, so that it counts as an ordinary character.</summary>
    private const string Punctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    /// <summary>Reads the text of a paragraph, a heading or a cell.</summary>
    /// <param name="content">The text. Several lines of a paragraph have line breaks between them.</param>
    /// <param name="firstLine">The line of the file where it begins.</param>
    /// <exception cref="ManualException">Thrown when it has something that manuals do not use.</exception>
    public IReadOnlyList<MarkdownText> Read(string content, int firstLine)
    {
        ThrowIfUnknown(content, firstLine);
        return ReadPart(content, firstLine);
    }

    /// <summary>Gives the words alone, as somebody reads them.</summary>
    public static string GetWords(IEnumerable<MarkdownText> texts)
    {
        return string.Concat(texts.Select(text => text switch
        {
            PlainText plain => plain.Content,
            CodeText code => code.Content,
            BoldText bold => GetWords(bold.Texts),
            ItalicText italic => GetWords(italic.Texts),
            LinkText link => GetWords(link.Texts),
            _ => "",
        }));
    }

    private List<MarkdownText> ReadPart(string content, int firstLine)
    {
        List<MarkdownText> texts = [];
        StringBuilder plain = new();
        int plainLine = firstLine;
        int line = firstLine;
        int place = 0;

        while (place < content.Length)
        {
            if (TryReadSpecial(content, place, line, out MarkdownText? special, out int length))
            {
                AddPlain();
                texts.Add(special);
                line += content.AsSpan(place, length).Count('\n');
                place += length;
                plainLine = line;
                continue;
            }

            if (content[place] == '\\' && place + 1 < content.Length && Punctuation.Contains(content[place + 1]))
            {
                place++;
            }

            line += content[place] == '\n' ? 1 : 0;
            plain.Append(content[place]);
            place++;
        }

        AddPlain();
        return texts;

        void AddPlain()
        {
            if (plain.Length > 0)
            {
                texts.Add(new PlainText(plain.ToString(), plainLine));
                plain.Clear();
            }
        }
    }

    private bool TryReadSpecial(string content, int place, int line, [NotNullWhen(true)] out MarkdownText? text, out int length)
    {
        (text, length) = content[place] switch
        {
            '`' => ReadCode(content, place, line),
            '*' or '_' => ReadBoldOrItalic(content, place, line),
            '[' => ReadLink(content, place, line),
            '!' when place + 1 < content.Length && content[place + 1] == '[' => ReadPicture(content, place, line),
            'h' when place == 0 || !char.IsLetterOrDigit(content[place - 1]) => ReadAddress(content, place, line),
            _ => (null, 0),
        };
        return text is not null;
    }

    /// <summary>Code ends at the same number of backticks as it begins with, and nothing inside it has a meaning.</summary>
    private static (MarkdownText? Text, int Length) ReadCode(string content, int place, int line)
    {
        Match code = Code().Match(content, place);

        if (!code.Success || code.Index != place)
        {
            return (null, 0);
        }

        string inside = code.Groups["code"].Value.Replace('\n', ' ');

        // One space at each end is only there to keep a backtick inside apart from those outside.
        if (inside.Length > 2 && inside[0] == ' ' && inside[^1] == ' ')
        {
            inside = inside[1..^1];
        }

        return (new CodeText(inside, line), code.Length);
    }

    private (MarkdownText? Text, int Length) ReadBoldOrItalic(string content, int place, int line)
    {
        char mark = content[place];
        int count = content.AsSpan(place).IndexOfAnyExcept(mark);

        // A star before a space is only a star, and so is an underscore inside a word.
        if (count is < 1 or > 3 || char.IsWhiteSpace(content[place + count]) || (mark == '_' && IsLetterAt(content, place - 1)))
        {
            return (null, 0);
        }

        int end = FindClosingMarks(content, place + count, mark, count);

        if (end < 0)
        {
            return (null, 0);
        }

        IReadOnlyList<MarkdownText> inside = ReadPart(content[(place + count)..end], line);
        MarkdownText text = count switch
        {
            1 => new ItalicText(inside, line),
            2 => new BoldText(inside, line),
            _ => new BoldText([new ItalicText(inside, line)], line),
        };
        return (text, end + count - place);
    }

    /// <summary>Finds as many marks as at the beginning, right behind a word and outside code.</summary>
    private static int FindClosingMarks(string content, int from, char mark, int count)
    {
        for (int place = from; place < content.Length; place++)
        {
            if (content[place] == '\\')
            {
                place++;
            }
            else if (content[place] == '`' && ReadCode(content, place, 0) is (not null, int codeLength))
            {
                place += codeLength - 1;
            }
            else if (content[place] == mark)
            {
                int found = content.AsSpan(place).IndexOfAnyExcept(mark);
                found = found < 0 ? content.Length - place : found;

                if (found == count && !char.IsWhiteSpace(content[place - 1]) && (mark != '_' || !IsLetterAt(content, place + count)))
                {
                    return place;
                }

                place += found - 1;
            }
        }

        return -1;
    }

    private (MarkdownText? Text, int Length) ReadLink(string content, int place, int line)
    {
        int end = FindClosingBracket(content, place);
        Match target = end < 0 ? Match.Empty : Target().Match(content, end + 1);

        return target.Success && target.Index == end + 1
            ? (new LinkText(target.Groups["target"].Value, ReadPart(content[(place + 1)..end], line), line), end + 1 + target.Length - place)
            : (null, 0);
    }

    private (MarkdownText? Text, int Length) ReadPicture(string content, int place, int line)
    {
        int end = FindClosingBracket(content, place + 1);
        Match target = end < 0 ? Match.Empty : Target().Match(content, end + 1);

        if (!target.Success || target.Index != end + 1)
        {
            return (null, 0);
        }

        string description = GetWords(ReadPart(content[(place + 2)..end], line));

        if (description.Length == 0)
        {
            throw ManualException.At(file, line, "The picture has no text that says what it shows. Write it between the [ and the ].");
        }

        return (new PictureText(target.Groups["target"].Value, description, Width: null, line), end + 1 + target.Length - place);
    }

    /// <summary>GitHub makes a link of an address that stands alone in a text.</summary>
    private static (MarkdownText? Text, int Length) ReadAddress(string content, int place, int line)
    {
        Match address = Address().Match(content, place);
        return address.Success && address.Index == place
            ? (new LinkText(address.Value, [new PlainText(address.Value, line)], line), address.Length)
            : (null, 0);
    }

    private static int FindClosingBracket(string content, int open)
    {
        int depth = 0;

        for (int place = open; place < content.Length; place++)
        {
            if (content[place] == '\\')
            {
                place++;
            }
            else if (content[place] == '`' && ReadCode(content, place, 0) is (not null, int codeLength))
            {
                place += codeLength - 1;
            }
            else if (content[place] is '[' or ']')
            {
                depth += content[place] == '[' ? 1 : -1;

                if (depth == 0)
                {
                    return place;
                }
            }
        }

        return -1;
    }

    private static bool IsLetterAt(string content, int place)
    {
        return place >= 0 && place < content.Length && char.IsLetterOrDigit(content[place]);
    }

    /// <summary>Looks for what GitHub gives a meaning that this reader does not know.</summary>
    private void ThrowIfUnknown(string content, int firstLine)
    {
        // Nothing inside code or behind a backslash has a meaning, so dots take its place. The line breaks stay, to count the lines.
        string outsideCode = CodeOrEscaped().Replace(
            content, found => string.Concat(found.Value.Select(letter => letter == '\n' ? '\n' : '.')));

        foreach ((Regex unknown, string mistake) in UnknownThings)
        {
            if (unknown.Match(outsideCode) is { Success: true } found)
            {
                throw ManualException.At(file, firstLine + outsideCode.AsSpan(0, found.Index).Count('\n'), $"\"{found.Value.Trim()}\" {mistake}");
            }
        }
    }

    [GeneratedRegex(@"(?<ticks>(?<!`)`+(?!`))(?<code>.+?)(?<!`)\k<ticks>(?!`)", RegexOptions.Singleline)]
    private static partial Regex Code();

    [GeneratedRegex(@"(?<ticks>(?<!`)`+(?!`)).+?(?<!`)\k<ticks>(?!`)|\\[!-/:-@\[-`{-~]", RegexOptions.Singleline)]
    private static partial Regex CodeOrEscaped();

    /// <summary>The address behind the text of a link, without spaces.</summary>
    [GeneratedRegex(@"\((?<target>[^\s()]*(\([^\s()]*\)[^\s()]*)*)\)")]
    private static partial Regex Target();

    [GeneratedRegex(@"https?://[^\s<>()\[\]`*|]*[^\s<>()\[\]`*|.,;:!?'""]")]
    private static partial Regex Address();

    [GeneratedRegex("</?[a-zA-Z][^>]*>?|<!|<https?:")]
    private static partial Regex HtmlTag();

    [GeneratedRegex("&(#[0-9]+|#[xX][0-9a-fA-F]+|[a-zA-Z][a-zA-Z0-9]*);")]
    private static partial Regex Entity();

    [GeneratedRegex("~~[^~]+~~")]
    private static partial Regex Struck();

    [GeneratedRegex(@"\[\^[^\]]+\]")]
    private static partial Regex Footnote();

    [GeneratedRegex(@"\]\[[^\]]*\]")]
    private static partial Regex LinkByName();

    [GeneratedRegex(@"[^\n]*(  +|\\)(?=\n)")]
    private static partial Regex HardBreak();
}
