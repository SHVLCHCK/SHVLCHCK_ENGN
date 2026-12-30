// 261228_code
// 261228_documentation
using System.Text.Json;
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Input;

/// <summary>What a line of a script says about typed or pasted text. One of the two values is there.</summary>
internal readonly record struct WrittenText(RecordedKeystroke? Keystroke, string? Mistake);

/// <summary>Reads the parts of a script that are about the keyboard, such as "press key left with shift".</summary>
internal static class WrittenKeystrokes
{
    /// <summary>Reads a line such as: type "Käse #1". Gives null when the line is about something else.</summary>
    public static WrittenText? FindText(string line)
    {
        string trimmed = line.Trim();
        bool isTyped = trimmed.StartsWith("type ", StringComparison.Ordinal);

        if (!isTyped && !trimmed.StartsWith("paste ", StringComparison.Ordinal))
        {
            return null;
        }

        string rest = trimmed[trimmed.IndexOf(' ')..].Trim();

        if (ReadQuotes(rest) is not string { Length: > 0 } text)
        {
            return new WrittenText(null, $"{rest} is not text in quotes. Write it like this: type \"Hello\"");
        }

        return new WrittenText(isTyped ? new RecordedKeystroke { Text = text } : new RecordedKeystroke { Paste = text }, null);
    }

    /// <summary>Reads a key with what is held together with it, such as "left with shift and control".</summary>
    public static (RecordedKeystroke? Keystroke, string? Mistake) ReadKey(string[] words)
    {
        bool hasShift = false;
        bool hasControl = false;

        switch (words[1..])
        {
            case []:
                break;
            case ["with", "shift"]:
                hasShift = true;
                break;
            case ["with", "control"]:
                hasControl = true;
                break;
            case ["with", "shift", "and", "control"] or ["with", "control", "and", "shift"]:
                hasShift = true;
                hasControl = true;
                break;
            default:
                return (null, $"'{string.Join(' ', words[1..])}' is not clear. After the key, write 'with shift', 'with control' or both.");
        }

        return ReadKey(words[0], hasShift, hasControl);
    }

    private static (RecordedKeystroke? Keystroke, string? Mistake) ReadKey(string word, bool hasShift, bool hasControl)
    {
        bool? shift = hasShift ? true : null;

        if (hasControl && word.Length == 1 && Keystroke.IsShortcutLetter(word[0]))
        {
            return (new RecordedKeystroke { Shortcut = word, Shift = shift }, null);
        }

        foreach (EditingKey key in Enum.GetValues<EditingKey>())
        {
            if (DescribeKey(key) == word)
            {
                return (new RecordedKeystroke { Key = key, Shift = shift, Control = hasControl ? true : null }, null);
            }
        }

        string[] names = [.. Enum.GetValues<EditingKey>().Select(DescribeKey)];
        string advice = CloseName.Find(word, names) is string closeName
            ? $"Did you mean '{closeName}'?"
            : $"The keys are: {string.Join(", ", names)}. A letter or digit needs 'with control'. To write letters, use type \"abc\".";
        return (null, $"There is no key named '{word}'. {advice}");
    }

    /// <summary>The name in a script is the one that recordings use too, such as "pageUp".</summary>
    private static string DescribeKey(EditingKey key)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(key.ToString());
    }

    /// <summary>Reads text in quotes the way JSON writes it, so that \n is a new line. Gives null when it is something else.</summary>
    private static string? ReadQuotes(string text)
    {
        // What follows the text can only be a comment.
        Utf8JsonReader reader = new(System.Text.Encoding.UTF8.GetBytes(text), isFinalBlock: false, state: default);

        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.String)
            {
                return null;
            }
        }
        catch (JsonException)
        {
            return null;
        }

        string rest = System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(text).AsSpan((int)reader.BytesConsumed)).Trim();
        return rest.Length == 0 || rest[0] == '#' ? reader.GetString() : null;
    }
}
