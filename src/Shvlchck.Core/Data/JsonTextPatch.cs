// 261228_code
// 261228_documentation
using System.Text;
using System.Text.Json;

namespace Shvlchck.Core.Data;

/// <summary>Changes single values in the text of a JSON file. Everything else stays as it is, down to the last space.</summary>
/// <remarks>
/// So a program can save a file that a person wrote, and Git shows only what really changed. A path has one step for each name, and
/// <c>[2]</c> for the third thing in a list.
/// </remarks>
internal static class JsonTextPatch
{
    /// <summary>Gives a value as it is written in the text, or null when it is not there.</summary>
    public static string? Find(string text, params ReadOnlySpan<string> path)
    {
        return Locate(text, path) is ValuePlace place ? text[place.Start..place.End] : null;
    }

    /// <summary>Replaces a value, or adds it when only its last step is missing.</summary>
    /// <param name="text">The whole file, which must be right as JSON.</param>
    /// <param name="path">Where the value is.</param>
    /// <param name="value">The new value, written as JSON.</param>
    /// <param name="before">In front of which value of the same group to add it. Without it, or when there is none, it comes last.</param>
    /// <returns>The new text.</returns>
    /// <exception cref="ArgumentException">The group that the value belongs to is not there.</exception>
    public static string Set(string text, ReadOnlySpan<string> path, string value, string? before = null)
    {
        if (Locate(text, path) is ValuePlace place)
        {
            return string.Concat(text.AsSpan(0, place.Start), value, text.AsSpan(place.End));
        }

        ValuePlace group = Locate(text, path[..^1])
            ?? throw new ArgumentException($"There is no group for '{string.Join('.', path.ToArray())}'.", nameof(path));
        string added = $"{Quote(path[^1])}: {value}";

        if (before is not null && Locate(text, [.. path[..^1], before]) is ValuePlace next)
        {
            string gap = text[FindGapStart(text, next.NameStart)..next.NameStart];
            return text.Insert(next.NameStart, $"{added},{(gap.Length == 0 ? " " : gap)}");
        }

        return AddLast(text, group, added);
    }

    /// <summary>Removes a value with its name and its comma. Nothing happens when it is not there.</summary>
    public static string Remove(string text, params ReadOnlySpan<string> path)
    {
        if (Locate(text, path) is not ValuePlace place)
        {
            return text;
        }

        int previous = FindGapStart(text, place.NameStart) - 1;

        if (text[previous] == ',')
        {
            return text.Remove(previous, place.End - previous);
        }

        // It is the first one, so the comma behind it goes.
        int next = SkipSpace(text, place.End);
        int end = text[next] == ',' ? SkipSpace(text, next + 1) : place.End;
        return text.Remove(place.NameStart, end - place.NameStart);
    }

    /// <summary>Adds something at the end of a list.</summary>
    /// <param name="text">The whole file.</param>
    /// <param name="list">Where the list is.</param>
    /// <param name="value">What to add, written as JSON.</param>
    /// <param name="emptyGap">What goes in front of the first thing of an empty list, such as a line break with its indent.</param>
    /// <returns>The new text.</returns>
    /// <exception cref="ArgumentException">The list is not there.</exception>
    public static string AddToList(string text, ReadOnlySpan<string> list, string value, string emptyGap = "")
    {
        ValuePlace place = Locate(text, list)
            ?? throw new ArgumentException($"There is no list '{string.Join('.', list.ToArray())}'.", nameof(list));
        bool isEmpty = text[SkipSpace(text, place.Start + 1)] == ']';

        // The file keeps its own kind of line breaks.
        if (text.Contains("\r\n", StringComparison.Ordinal))
        {
            value = value.Replace("\n", "\r\n", StringComparison.Ordinal);
            emptyGap = emptyGap.Replace("\n", "\r\n", StringComparison.Ordinal);
        }

        // The bracket behind the only thing stands one step to the left of it.
        return isEmpty
            ? $"{text[..(place.Start + 1)]}{emptyGap}{value}{RemoveOneIndent(emptyGap)}{text[(place.End - 1)..]}"
            : AddLast(text, place, value);
    }

    /// <summary>Lets two values change places, such as two things of a list. Everything around them stays.</summary>
    public static string Swap(string text, ReadOnlySpan<string> path, ReadOnlySpan<string> otherPath)
    {
        if (Locate(text, path) is not ValuePlace place || Locate(text, otherPath) is not ValuePlace other || place == other)
        {
            return text;
        }

        (ValuePlace first, ValuePlace second) = place.Start < other.Start ? (place, other) : (other, place);
        string between = text[first.End..second.Start];
        return $"{text[..first.Start]}{text[second.Start..second.End]}{between}{text[first.Start..first.End]}{text[second.End..]}";
    }

    /// <summary>Gives a value another name. Nothing happens when it is not there.</summary>
    public static string Rename(string text, ReadOnlySpan<string> path, string newName)
    {
        return Locate(text, path) is ValuePlace place
            ? string.Concat(text.AsSpan(0, place.NameStart), Quote(newName), text.AsSpan(FindNameEnd(text, place.NameStart)))
            : text;
    }

    /// <summary>Replaces many values at once, which is much faster than one after the other.</summary>
    /// <param name="text">The whole file.</param>
    /// <param name="values">The new values, written as JSON, with the steps of their paths joined by <c>/</c>. All of them must be there.</param>
    public static string SetAll(string text, IReadOnlyDictionary<string, string> values)
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Utf8JsonReader reader = new(json);
        StringBuilder result = new(text.Length);
        int copied = 0;
        reader.Read();
        CopyWithValues(ref reader, "", json, values, result, ref copied);
        result.Append(Encoding.UTF8.GetString(json, copied, json.Length - copied));
        return result.ToString();
    }

    /// <summary>Writes a text the way JSON needs it, with its quotes.</summary>
    public static string Quote(string text)
    {
        using MemoryStream stream = new();

        using (Utf8JsonWriter writer = new(stream, ReadableJson.WriterOptions))
        {
            writer.WriteStringValue(text);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string AddLast(string text, ValuePlace group, string added)
    {
        int first = SkipSpace(text, group.Start + 1);
        int closing = group.End - 1;

        if (first == closing)
        {
            return string.Concat(text.AsSpan(0, group.Start + 1), $" {added} ", text.AsSpan(closing));
        }

        // Whatever is between the brace and the first value also fits between two values: a line break with its indent, or a space.
        string gap = text[(group.Start + 1)..first];
        int lastEnd = FindGapStart(text, closing);
        return text.Insert(lastEnd, $",{(gap.Length == 0 ? " " : gap)}{added}");
    }

    private static void CopyWithValues(
        ref Utf8JsonReader reader, string path, byte[] json, IReadOnlyDictionary<string, string> values, StringBuilder result, ref int copied)
    {
        if (values.TryGetValue(path, out string? value))
        {
            int start = (int)reader.TokenStartIndex;
            reader.Skip();
            result.Append(Encoding.UTF8.GetString(json, copied, start - copied)).Append(value);
            copied = (int)reader.BytesConsumed;
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                string name = reader.GetString()!;
                reader.Read();
                CopyWithValues(ref reader, Join(path, name), json, values, result, ref copied);
            }
        }
        else if (reader.TokenType == JsonTokenType.StartArray)
        {
            for (int index = 0; reader.Read() && reader.TokenType != JsonTokenType.EndArray; index++)
            {
                CopyWithValues(ref reader, Join(path, $"[{index}]"), json, values, result, ref copied);
            }
        }
    }

    private static string Join(string path, string step)
    {
        return path.Length == 0 ? step : $"{path}/{step}";
    }

    private static string RemoveOneIndent(string gap)
    {
        const string Indent = "  ";
        return gap.EndsWith(Indent, StringComparison.Ordinal) ? gap[..^Indent.Length] : gap;
    }

    /// <summary>Gives where a name in quotes ends. A quote with a backslash belongs to the name.</summary>
    private static int FindNameEnd(string text, int start)
    {
        int end = start + 1;

        while (text[end] != '"')
        {
            end += text[end] == '\\' ? 2 : 1;
        }

        return end + 1;
    }

    private static int SkipSpace(string text, int start)
    {
        while (char.IsWhiteSpace(text[start]))
        {
            start++;
        }

        return start;
    }

    /// <summary>Goes back over spaces and line breaks.</summary>
    private static int FindGapStart(string text, int end)
    {
        while (end > 0 && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return end;
    }

    private static ValuePlace? Locate(string text, ReadOnlySpan<string> path)
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Utf8JsonReader reader = new(json);
        reader.Read();
        long nameStart = reader.TokenStartIndex;

        foreach (string step in path)
        {
            bool isFound = step.StartsWith('[') ? MoveToItem(ref reader, step) : MoveToNamedValue(ref reader, step, ref nameStart);

            if (!isFound)
            {
                return null;
            }

            nameStart = step.StartsWith('[') ? reader.TokenStartIndex : nameStart;
        }

        long start = reader.TokenStartIndex;
        reader.Skip();
        return new ValuePlace(CountCharacters(json, nameStart), CountCharacters(json, start), CountCharacters(json, reader.BytesConsumed));
    }

    private static int CountCharacters(byte[] json, long bytes)
    {
        return Encoding.UTF8.GetCharCount(json, 0, (int)bytes);
    }

    private static bool MoveToNamedValue(ref Utf8JsonReader reader, string name, ref long nameStart)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            return false;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            bool isWanted = reader.ValueTextEquals(name);
            nameStart = reader.TokenStartIndex;
            reader.Read();

            if (isWanted)
            {
                return true;
            }

            reader.Skip();
        }

        return false;
    }

    private static bool MoveToItem(ref Utf8JsonReader reader, string step)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            return false;
        }

        for (int left = int.Parse(step.AsSpan(1..^1)); reader.Read() && reader.TokenType != JsonTokenType.EndArray; left--)
        {
            if (left == 0)
            {
                return true;
            }

            reader.Skip();
        }

        return false;
    }

    /// <summary>Where a value is, in characters of the text.</summary>
    /// <param name="NameStart">Where its name begins, or the value itself in a list.</param>
    /// <param name="Start">Where the value begins.</param>
    /// <param name="End">Behind its last character.</param>
    private readonly record struct ValuePlace(int NameStart, int Start, int End);
}
