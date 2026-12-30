// 261229_code
// 261229_documentation
namespace Shvlchck.Core.Portable;

/// <summary>Decides by its name whether a player's file belongs to the settings or to the saved games. This is the only place that does.</summary>
internal static class PlayerFileSorting
{
    /// <summary>Everything in this folder of a game's own belongs to the settings too.</summary>
    private const string SettingsFolder = "settings/";

    private const string FileExtension = ".json";

    private static readonly HashSet<string> SettingsFiles = ["settings.json", "controls.json", "preferences.json"];

    /// <summary>Finds out whether a file belongs to the settings. All others belong to the saved games.</summary>
    /// <param name="name">
    /// The name that the game gave the file, such as "settings.json" or "saves/first.json". A copy that is kept because it could not be
    /// read, such as "settings.json.unreadable-2", belongs where the file does.
    /// </param>
    public static bool IsSetting(string name)
    {
        return name.StartsWith(SettingsFolder, StringComparison.Ordinal) || SettingsFiles.Contains(RemoveKeptEnding(name));
    }

    private static string RemoveKeptEnding(string name)
    {
        int end = name.IndexOf(FileExtension + PlayerFiles.UnreadableExtension, StringComparison.Ordinal);
        return end < 0 ? name : name[..(end + FileExtension.Length)];
    }
}
