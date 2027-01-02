// 270101_code
// 270101_documentation
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.Pictures;

/// <summary>Reads the options that say which pictures somebody looks for, and how one is copied.</summary>
internal static class PictureOptions
{
    /// <summary>The option for our main characters.</summary>
    public const string Reserved = "--reserved";

    /// <summary>The option with which other files of the game may be replaced.</summary>
    public const string Replace = "--replace";

    private const string Kind = "--kind";
    private const string Theme = "--theme";
    private const string Style = "--style";
    private const string View = "--view";

    /// <summary>Reads what follows the name of the command.</summary>
    /// <exception cref="PictureOptionException">Thrown when an option or its value does not exist.</exception>
    public static PictureFilter Read(IReadOnlyList<string> options)
    {
        PictureFilter filter = new();

        for (int index = 0; index < options.Count; index++)
        {
            string option = options[index];

            if (option == Reserved)
            {
                filter = filter with { IsForReserved = true };
                continue;
            }

            string? word = index + 1 < options.Count ? options[index + 1] : null;
            index++;
            filter = option switch
            {
                Kind => filter with { Kind = ReadValue<PictureKind>(option, word) },
                Theme => filter with { Theme = ReadValue<PictureTheme>(option, word) },
                Style => filter with { Style = ReadValue<PictureStyle>(option, word) },
                View => filter with { View = ReadValue<PictureView>(option, word) },
                _ => throw new PictureOptionException(
                    $"The pictures command does not know '{option}'. It has {Kind}, {Theme}, {Style}, {View} and {Reserved}. "
                        + "To copy a picture into a game, write its name and then the folder of the game."),
            };
        }

        return filter;
    }

    /// <summary>Reads what follows the picture and the game.</summary>
    /// <exception cref="PictureOptionException">Thrown when an option does not exist.</exception>
    public static (bool IsForReserved, bool CanReplace) ReadForCopy(IReadOnlyList<string> options)
    {
        string? unknown = options.FirstOrDefault(option => option is not (Reserved or Replace));
        return unknown is null
            ? (options.Contains(Reserved), options.Contains(Replace))
            : throw new PictureOptionException($"Copying a picture does not know '{unknown}'. After the folder of the game it has {Reserved} and {Replace}.");
    }

    private static TValue ReadValue<TValue>(string option, string? word)
        where TValue : struct, Enum
    {
        foreach (TValue value in Enum.GetValues<TValue>())
        {
            if (string.Equals(PictureWords.GetCommandWord(value), word, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        string words = string.Join(", ", Enum.GetValues<TValue>().Select(value => PictureWords.GetCommandWord(value)));
        string problem = word is null ? $"{option} needs a word after it." : $"{option} cannot be '{word}'.";
        throw new PictureOptionException($"{problem} Use one of these: {words}.");
    }
}

/// <summary>An option that the pictures command does not understand.</summary>
/// <param name="message">What is wrong, and what would be right.</param>
internal sealed class PictureOptionException(string message) : Exception(message);
