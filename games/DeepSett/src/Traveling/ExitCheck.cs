// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Traveling;

/// <summary>What an area has for going from one to another.</summary>
/// <param name="FileName">The file of the area.</param>
/// <param name="Exits">The ways out, by their names.</param>
/// <param name="Places">The names of the places where somebody can arrive.</param>
internal sealed record AreaLinks(string FileName, IReadOnlyDictionary<string, AreaExit> Exits, IReadOnlyCollection<string> Places);

/// <summary>A mistake in the file of an area.</summary>
/// <param name="FileName">The file.</param>
/// <param name="Message">Where it is, what is wrong and how to correct it.</param>
internal readonly record struct ExitMistake(string FileName, string Message);

/// <summary>Finds exits that lead nowhere.</summary>
internal static class ExitCheck
{
    private const string TargetProperty = "leadsTo";
    private const string PlaceProperty = "place";

    /// <summary>Looks where every exit of every area leads.</summary>
    /// <param name="data">The game's data, for finding the line of a mistake.</param>
    /// <param name="areas">All areas of the game.</param>
    /// <param name="exitsPath">The name of the group with the exits in the file of an area.</param>
    /// <returns>All mistakes. It is empty when everything is right.</returns>
    public static IReadOnlyList<ExitMistake> FindMistakes(GameData data, IReadOnlyList<AreaLinks> areas, string exitsPath)
    {
        Dictionary<string, AreaLinks> areasByFile = areas.ToDictionary(area => area.FileName);
        List<ExitMistake> mistakes = [];

        foreach (AreaLinks area in areas)
        {
            foreach ((string name, AreaExit exit) in area.Exits)
            {
                if (FindMistake(exit, name, areasByFile) is (string property, string message))
                {
                    FilePlace place = FindPlace(data.ReadBytes(area.FileName), exitsPath, name, property);
                    mistakes.Add(new ExitMistake(area.FileName, $"{place}: {message}"));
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
