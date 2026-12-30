// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shvlchck.Core.Data;

/// <summary>Compares one value of a JSON file with what it must be. <see cref="DataFileChecker"/> walks through the file and asks it.</summary>
internal static class DataValueChecker
{
    private static readonly TimeSpan LongestPatternTime = TimeSpan.FromSeconds(1);

    /// <summary>Returns null when a single value is good, or how to fix it.</summary>
    public static string? FindMistake(ref Utf8JsonReader reader, DataShape shape)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return "Give it a value. If the value may be left out, remove its name too.";
        }

        return shape switch
        {
            TextShape text => FindMistakeInText(ref reader, text),
            ChoiceShape choice => FindMistakeInChoice(ref reader, choice),
            NumberShape number => FindMistakeInNumber(ref reader, number),
            AmountShape amount => FindMistakeInAmount(reader, amount),
            SwitchShape => reader.TokenType is JsonTokenType.True or JsonTokenType.False ? null : "Write true or false, without quotes.",
            ListShape => "Put [ before the values and ] after them.",
            _ => "Put { before the values and } after them.",
        };
    }

    private static string? FindMistakeInText(ref Utf8JsonReader reader, TextShape shape)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            return "Put the text in double quotes.";
        }

        string text = reader.GetString()!;

        if (shape.Pattern is not null && !IsWholeMatch(text, shape.Pattern))
        {
            return "Change it to fit.";
        }

        string endings = shape.OtherFileExtension is null ? $"{shape.FileExtension}" : $"{shape.FileExtension} or {shape.OtherFileExtension}";
        return shape.FileExtension is null || shape.NamesFile(text) ? null : $"Name a file that ends in {endings}.";
    }

    private static bool IsWholeMatch(string text, string pattern)
    {
        // In .NET, a $ also matches before a line break at the very end, which schemas do not allow.
        return !text.EndsWith('\n') && Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant, LongestPatternTime);
    }

    private static string? FindMistakeInChoice(ref Utf8JsonReader reader, ChoiceShape shape)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            return "Write one of the names in double quotes.";
        }

        string name = reader.GetString()!;

        if (shape.Names.Contains(name))
        {
            return null;
        }

        return CloseName.Find(name, shape.Names) is string closeName ? $"Did you mean \"{closeName}\"?" : "Use one of those names.";
    }

    private static string? FindMistakeInNumber(ref Utf8JsonReader reader, NumberShape shape)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            bool isQuotedNumber = double.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out _);
            return isQuotedNumber ? "Remove the quotes around the number." : "Write a number, without quotes.";
        }

        if (reader.TokenType != JsonTokenType.Number)
        {
            return "Write a number, without quotes.";
        }

        double number = reader.TryGetDouble(out double value) ? value : double.PositiveInfinity;

        if (number < shape.SmallestAllowed || number > shape.LargestAllowed)
        {
            bool isTooSmall = number < shape.SmallestAllowed;
            double limit = isTooSmall ? shape.SmallestAllowed : shape.LargestAllowed;
            return string.Create(CultureInfo.InvariantCulture, $"Use {limit} or {(isTooSmall ? "more" : "less")}.");
        }

        // 5.0 is refused too, because .NET cannot read it as a whole number.
        return shape.IsWhole && !IsWhole(ref reader, shape) ? "Write it without a decimal point or exponent." : null;
    }

    /// <summary>Gets a copy of the reader, because the caller goes on from the beginning of the value.</summary>
    private static string? FindMistakeInAmount(Utf8JsonReader reader, AmountShape shape)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String when shape.CanUseCurve:
                return null;

            case JsonTokenType.String when !double.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out _):
                return "This value stays the same, so it cannot have a curve. Write a number or a range.";

            case JsonTokenType.StartArray:
                return FindMistakeInRange(ref reader, shape);

            default:
                return FindMistakeInNumber(ref reader, shape.Number);
        }
    }

    private static string? FindMistakeInRange(ref Utf8JsonReader reader, AmountShape shape)
    {
        reader.Read();
        bool hasCurve = reader.TokenType == JsonTokenType.String && shape.CanUseCurve;

        if (hasCurve)
        {
            reader.Read();
        }

        List<double> numbers = [];

        for (; reader.TokenType != JsonTokenType.EndArray; reader.Read())
        {
            if (FindMistakeInNumber(ref reader, shape.Number) is string mistake)
            {
                return mistake;
            }

            numbers.Add(reader.GetDouble());
        }

        return (numbers.Count, hasCurve) switch
        {
            (1, false) => "Write a single number without the [ ].",
            (1, true) => null,
            (2, _) => numbers[0] <= numbers[1] ? null : "Write the smaller number first.",
            (_, true) => "Write one or two numbers after the name of the curve.",
            _ => "Write two numbers, the smallest and the largest.",
        };
    }

    private static bool IsWhole(ref Utf8JsonReader reader, NumberShape shape)
    {
        return shape.Maximum > int.MaxValue ? reader.TryGetUInt64(out _) : reader.TryGetInt32(out _);
    }
}
