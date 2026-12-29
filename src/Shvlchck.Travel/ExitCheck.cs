// 261226_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Travel;

/// <summary>Finds exits that lead nowhere. A player would come to such a mistake much later, so look for it when the game starts.</summary>
public static class ExitCheck
{
    private const string TargetProperty = "leadsTo";
    private const string PlaceProperty = "place";

    /// <summary>Looks where every exit of every area leads.</summary>
    /// <param name="data">The game's data, for finding the line of a mistake.</param>
    /// <param name="areas">All areas of the game.</param>
    /// <param name="exitsPath">
    /// The name of the group with the exits in the file of an area. When it is in another group, the names that lead to it have dots
    /// between them.
    /// </param>
    /// <exception cref="ShvlchckException">
    /// Thrown when an exit leads to an area or a place that does not exist. The message lists all of them with their lines and columns.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when two areas have the same file name.</exception>
    public static void ThrowIfWrong(GameData data, IEnumerable<AreaLinks> areas, string exitsPath = "exits")
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(areas);
        ArgumentException.ThrowIfNullOrEmpty(exitsPath);
        IReadOnlyList<string> mistakes = FindMistakes(data, [.. areas], exitsPath);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(TravelErrorCodes.WrongExit, string.Join(Environment.NewLine, mistakes));
        }
    }

    private static List<string> FindMistakes(GameData data, IReadOnlyList<AreaLinks> areas, string exitsPath)
    {
        Dictionary<string, AreaLinks> areasByFile = areas.ToDictionary(area => area.FileName);
        List<string> mistakes = [];

        foreach (AreaLinks area in areas)
        {
            foreach ((string name, AreaExit exit) in area.Exits)
            {
                if (FindMistake(exit, name, areasByFile) is (string property, string message))
                {
                    FilePlace place = FindPlace(data.ReadBytes(area.FileName), exitsPath, name, property);
                    mistakes.Add($"{area.FileName}, {place}: {message}");
                }
            }
        }

        return mistakes;
    }

    private static (string Property, string Message)? FindMistake(AreaExit exit, string name, Dictionary<string, AreaLinks> areasByFile)
    {
        if (!areasByFile.TryGetValue(exit.LeadsTo, out AreaLinks? target))
        {
            return (TargetProperty, $"The exit '{name}' leads to '{exit.LeadsTo}', which is not an area of the game. The areas are "
                + $"{ListNames(areasByFile.Keys)}.");
        }

        return target.Places.Contains(exit.Place)
            ? null
            : (PlaceProperty, $"The exit '{name}' leads to the place '{exit.Place}', which {exit.LeadsTo} does not have. Its places are "
                + $"{ListNames(target.Places)}.");
    }

    /// <summary>Names with a dot or a bracket cannot be a part of a path, so for them it is the line of the exit.</summary>
    private static FilePlace FindPlace(byte[] file, string exitsPath, string exit, string property)
    {
        return exit.AsSpan().IndexOfAny('.', '[') >= 0
            ? JsonPlaceFinder.FindName(file, exitsPath, exit)
            : JsonPlaceFinder.FindValue(file, $"{exitsPath}.{exit}.{property}");
    }

    private static string ListNames(IEnumerable<string> names)
    {
        return string.Join(", ", names.Order(StringComparer.Ordinal));
    }
}
