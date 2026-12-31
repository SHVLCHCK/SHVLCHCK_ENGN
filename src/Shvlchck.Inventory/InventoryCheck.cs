// 261231_code
// 261231_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Inventory;

/// <summary>Finds the mistakes in an <see cref="InventoryFile"/> that its schema cannot find.</summary>
internal static class InventoryCheck
{
    private const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    private const string ThingsPath = "things";

    /// <summary>Finds all mistakes. Each begins with its line and column.</summary>
    public static IEnumerable<string> FindMistakes(InventoryFile file, byte[] contents)
    {
        string[] mistakes =
        [
            .. file.Things.Keys
                .Where(name => !IsPossibleName(name))
                .Select(name => $"{JsonPlaceFinder.FindName(contents, ThingsPath, name)}: {DescribeWrongName(name)}"),
            .. Enumerable.Range(0, file.Grids.Count)
                .SelectMany(grid => FindMistakesOfGrid(file, grid))
                .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
        ];

        // Only grids without a mistake can be filled to find out whether everything fits.
        return mistakes.Length > 0
            ? mistakes
            : FindMistakesOfBeginning(file).Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}");
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfGrid(InventoryFile file, int number)
    {
        InventoryGrid grid = file.Grids[number];
        string path = $"grids[{number}]";

        if (!IsPossibleName(grid.Name))
        {
            yield return ($"{path}.name", DescribeWrongName(grid.Name));
        }

        if (file.Grids.Take(number).Any(other => other.Name == grid.Name))
        {
            yield return ($"{path}.name", $"There are two grids with the name '{grid.Name}', so a saved game could not tell them apart.");
        }

        if (grid.Squares is null == grid.Places is null)
        {
            yield return (path, $"The grid '{grid.Name}' needs either 'squares' or 'places', and not both.");
        }

        if (grid.Places is { Count: 0 })
        {
            yield return ($"{path}.places", $"The grid '{grid.Name}' has no place. Add one.");
        }

        string[] kinds = [.. file.Things.Values.Select(thing => thing.Kind).Distinct()];

        for (int place = 0; place < (grid.Places?.Count ?? 0); place++)
        {
            if (grid.Places![place].Accepts.FirstOrDefault(kind => !kinds.Contains(kind)) is string unknown)
            {
                yield return ($"{path}.places[{place}].accepts", $"No thing is of the kind '{unknown}'. The kinds are {List(kinds)}.");
            }
        }

        foreach (string thing in grid.Begins?.Keys.Where(thing => !file.Things.ContainsKey(thing)) ?? [])
        {
            yield return ($"{path}.begins.{thing}", $"There is no thing '{thing}'. The things are {List(file.Things.Keys)}.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfBeginning(InventoryFile file)
    {
        ThingGrids grids = file.CreateGrids(isEmpty: true);

        for (int number = 0; number < file.Grids.Count; number++)
        {
            InventoryGrid grid = file.Grids[number];

            foreach ((string thing, int count) in grid.Begins ?? new Dictionary<string, int>())
            {
                if (grids.Add(number, new ThingStack(thing, count)) != MoveAnswer.Done)
                {
                    yield return ($"grids[{number}].begins.{thing}", $"There is no room for {count} of '{thing}' in the grid '{grid.Name}'.");
                }
            }

            for (int place = 0; place < (grid.Places?.Count ?? 0); place++)
            {
                if (grid.Places![place].IsNeeded == true && grids[new SquarePlace(number, place)].IsEmpty)
                {
                    yield return ($"grids[{number}].places[{place}]", $"'{grid.Places[place].Word}' must never be empty, so 'begins' needs something for it.");
                }
            }
        }
    }

    private static bool IsPossibleName(string name)
    {
        return !name.EndsWith('\n') && Regex.IsMatch(name, NamePattern);
    }

    private static string DescribeWrongName(string name)
    {
        return $"The name '{name}' is not possible. Use small letters, numbers and single hyphens, such as 'red-hat'.";
    }

    private static string List(IEnumerable<string> names)
    {
        return string.Join(", ", names.Select(name => $"'{name}'"));
    }
}
