// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>A mistake in a file, with the names that lead to it there.</summary>
internal readonly record struct CardMistake(string Path, string Message, string? WrongName = null);

/// <summary>Turns the mistakes of a file into one message.</summary>
internal static class CardMistakes
{
    public const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    public static void ThrowIfAny(string fileName, byte[] contents, IReadOnlyList<CardMistake> mistakes)
    {
        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(
                CardMatchErrorCodes.WrongCards,
                string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {FindPlace(contents, mistake)}: {mistake.Message}")));
        }
    }

    public static string ListNames(IEnumerable<string> names)
    {
        string list = string.Join(", ", names.Select(name => $"'{name}'"));
        return list.Length == 0 ? "none" : list;
    }

    public static CardMistake DescribeWrongName(string path, string name)
    {
        return new CardMistake(
            path, $"The name '{name}' cannot be used. It must be lowercase letters and digits, with hyphens between words, such as gate-guard.", name);
    }

    /// <summary>A wrong name cannot be a part of a path, so it is found in the group around it. An empty path is the whole file.</summary>
    private static FilePlace FindPlace(byte[] contents, CardMistake mistake)
    {
        return mistake.Path.Length == 0 ? new FilePlace(1, 1)
            : mistake.WrongName is string name
            ? JsonPlaceFinder.FindName(contents, mistake.Path, name)
            : JsonPlaceFinder.FindValue(contents, mistake.Path);
    }
}
