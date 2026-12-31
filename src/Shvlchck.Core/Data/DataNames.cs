// 261231_code
// 261231_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Core.Data;

/// <summary>The rule for the names of data files. It is strict so that every name works on every system.</summary>
internal static partial class DataNames
{
    /// <summary>The name of a file may begin with this. It marks a plain picture, sound or other file that a game still has to replace with its own.</summary>
    private const string PlaceholderStart = "placeholder_";

    private const string Rule =
        "Names use only lowercase letters, digits, hyphens and dots, with / between folders, such as art/red-ball.png. Only the beginning "
            + $"{PlaceholderStart} has an underscore, for a file that will be replaced.";

    /// <summary>Windows keeps these names for devices, with or without an extension.</summary>
    private static readonly HashSet<string> WindowsDevices =
    [
        "con", "prn", "aux", "nul",
        "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9",
        "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9",
    ];

    /// <summary>Files that Windows and macOS put into folders by themselves.</summary>
    private static readonly HashSet<string> SystemFiles = [".DS_Store", "Thumbs.db", "desktop.ini"];

    /// <summary>Returns null when the name is allowed, or what is wrong and how to fix it.</summary>
    public static string? FindMistake(string name)
    {
        if (!AllowedName.IsMatch(name))
        {
            string suggestion = Tidy(name);
            string advice = AllowedName.IsMatch(suggestion) ? $" Use '{suggestion}'." : "";
            return $"'{name}' is not a name that a data file can have. {Rule}{advice}";
        }

        string? device = name.Split('/').FirstOrDefault(part => WindowsDevices.Contains(part.Split('.')[0]));
        return device is null
            ? null
            : $"'{name}' does not work on Windows, which keeps the name '{device.Split('.')[0]}' for itself. Choose another name.";
    }

    public static bool IsSystemFile(string name)
    {
        return SystemFiles.Contains(name[(name.LastIndexOf('/') + 1)..]);
    }

    /// <summary>Changes what people usually get wrong. The result is only a suggestion, and may still not be allowed.</summary>
    public static string Tidy(string name)
    {
        string tidy = name.ToLowerInvariant().Replace('\\', '/').Replace(' ', '-').TrimStart('/');
        int start = tidy.LastIndexOf('/') + 1;
        string folders = tidy[..start].Replace('_', '-');
        return tidy[start..].StartsWith(PlaceholderStart, StringComparison.Ordinal)
            ? folders + PlaceholderStart + tidy[(start + PlaceholderStart.Length)..].Replace('_', '-')
            : folders + tidy[start..].Replace('_', '-');
    }

    [GeneratedRegex(@"\A([a-z0-9]+([.-][a-z0-9]+)*/)*(placeholder_)?[a-z0-9]+([.-][a-z0-9]+)*\z")]
    private static partial Regex AllowedName { get; }
}
