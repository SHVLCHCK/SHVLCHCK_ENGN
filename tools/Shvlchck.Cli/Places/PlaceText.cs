// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Cli.New;

namespace Shvlchck.Cli.Places;

/// <summary>Changes the files of a place in Common Ground so that they fit into another game.</summary>
/// <remarks>Common Ground has a map to which a key leads back. Other games have a title screen, to which the pause menu leads.</remarks>
internal static partial class PlaceText
{
    private const string MapAction = "back-to-map";
    private const string PauseAction = "pause";

    /// <summary>Gives C# code the names of the game, and today's date.</summary>
    /// <param name="code">A C# file of Common Ground or of its tests.</param>
    /// <param name="gameName">The name of the game in the code.</param>
    public static string AdaptCode(string code, string gameName)
    {
        string named = code
            .Replace(CommonGround.RootNamespace, $"Shvlchck.Games.{gameName}", StringComparison.Ordinal)
            .Replace("Shvlchck.Spaces.Tests", $"Shvlchck.{gameName}.Tests", StringComparison.Ordinal)
            .Replace("SpacesGame", $"{gameName}Game", StringComparison.Ordinal)
            .Replace(MapAction, PauseAction, StringComparison.Ordinal);
        return CodeDates.DateToday(named);
    }

    /// <summary>Takes the key that leads to the map out of the texts for the player, or writes the one for a pause instead.</summary>
    public static string AdaptData(string json)
    {
        return string.Join('\n', json.Split('\n').Select(AdaptLine));
    }

    private static string AdaptLine(string line)
    {
        return line.Contains($"{{{PauseAction}}}", StringComparison.Ordinal)
            ? WayToMap().Replace(line, "")
            : line.Replace($"Map: {{{MapAction}}}", $"Pause: {{{PauseAction}}}", StringComparison.Ordinal);
    }

    [GeneratedRegex(@" *Map: \{back-to-map\}\.")]
    private static partial Regex WayToMap();
}
