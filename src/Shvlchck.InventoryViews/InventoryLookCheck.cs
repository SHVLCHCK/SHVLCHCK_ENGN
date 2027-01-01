// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.InventoryViews;

/// <summary>Finds the mistakes in an <see cref="InventoryLookFile"/> that its schema cannot find.</summary>
internal static class InventoryLookCheck
{
    /// <summary>Finds all mistakes. Each begins with its line and column.</summary>
    public static IEnumerable<string> FindMistakes(InventoryLookFile file, IReadOnlyList<ThingGridRule> grids, byte[] contents)
    {
        return FindMistakesOfTexts(file, grids)
            .Concat(Enumerable.Range(0, file.Layouts.Count).SelectMany(layout => FindMistakesOfLayout(file, grids, layout)))
            .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}");
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfTexts(InventoryLookFile file, IReadOnlyList<ThingGridRule> grids)
    {
        foreach (string name in Enum.GetValues<MoveAnswer>().Where(answer => answer != MoveAnswer.Done).Select(InventoryLookFile.GetName))
        {
            if (!file.Answers.ContainsKey(name))
            {
                yield return ("answers", $"'answers' needs a text for '{name}'.");
            }
        }

        foreach (string name in file.Closed?.Keys.Where(name => !grids.Any(grid => grid.Name == name)) ?? [])
        {
            yield return ($"closed.{name}", $"There is no grid '{name}'. The grids are {ListNames(grids)}.");
        }

        if (file.Buttons.Count(button => button.Command == InventoryCommand.Close) != 1)
        {
            yield return ("buttons", "'buttons' needs exactly one for 'close', or somebody with only a mouse could not leave the page.");
        }

        for (int button = 0; button < file.Buttons.Count; button++)
        {
            if (file.Buttons.Take(button).Any(other => other.Command == file.Buttons[button].Command))
            {
                yield return ($"buttons[{button}]", "There is a button for this already.");
            }
        }

        if (file.Layouts.Count == 0)
        {
            yield return ("layouts", "'layouts' needs at least one.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfLayout(InventoryLookFile file, IReadOnlyList<ThingGridRule> grids, int number)
    {
        InventoryLayoutLook layout = file.Layouts[number];
        string path = $"layouts[{number}]";
        (string Path, string Message)[] mistakes = [.. FindWrongLists(layout, path).Concat(FindWrongGrids(file, grids, layout, path))];
        return mistakes.Length > 0 ? mistakes : FindWrongBoxes(file, grids, layout, path);
    }

    private static IEnumerable<(string Path, string Message)> FindWrongLists(InventoryLayoutLook layout, string path)
    {
        foreach ((string name, IReadOnlyList<float>? numbers, int count) in new[]
        {
            ("hint", layout.Hint, 4), ("notes", layout.Notes, 2), ("message", layout.Message, 2), ("buttons", layout.Buttons, 2), ("buttonSize", layout.ButtonSize, 2),
        })
        {
            if (numbers is not null && numbers.Count != count)
            {
                yield return ($"{path}.{name}", $"'{name}' needs {count} numbers, but it has {numbers.Count}.");
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindWrongGrids(
        InventoryLookFile file, IReadOnlyList<ThingGridRule> grids, InventoryLayoutLook layout, string path)
    {
        foreach (string name in layout.Grids.Keys.Where(name => !grids.Any(grid => grid.Name == name)))
        {
            yield return ($"{path}.grids.{name}", $"There is no grid '{name}'. The grids are {ListNames(grids)}.");
        }

        // A thing must not disappear because somebody makes the window narrow.
        foreach (string name in file.Layouts[0].Grids.Keys.Where(name => !layout.Grids.ContainsKey(name)))
        {
            yield return ($"{path}.grids", $"The first layout shows the grid '{name}', so this one needs it too.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindWrongBoxes(
        InventoryLookFile file, IReadOnlyList<ThingGridRule> grids, InventoryLayoutLook layout, string path)
    {
        (string Path, string Name, MenuBox Box)[] boxes =
        [
            .. from grid in grids
               where layout.Grids.ContainsKey(grid.Name)
               from square in Enumerable.Range(0, grid.Squares.Count)
               select ($"{path}.grids.{grid.Name}", $"Square {square} of the grid '{grid.Name}'", InventoryLayout.GetSquare(layout, grid.Name, square)),
            .. file.Buttons.Select((button, index) => ($"{path}.buttons", $"The button '{button.Text}'", InventoryLayout.GetButton(layout, index))),
        ];

        // One mistake for each grid is enough, because the next squares are wrong for the same reason.
        HashSet<string> told = [];

        for (int index = 0; index < boxes.Length; index++)
        {
            (string place, string name, MenuBox box) = boxes[index];

            if (box.Left < 0f || box.Top < 0f || box.Right > layout.Width || box.Bottom > layout.Height)
            {
                if (told.Add(place))
                {
                    yield return (place, $"{name} is outside of the design, which is {layout.Width} by {layout.Height}.");
                }
            }
            else if (boxes.Take(index).FirstOrDefault(other => IsOnTop(box, other.Box)) is { Name: string below } && told.Add(place))
            {
                yield return (place, $"{name} lies on top of this: {below}.");
            }
        }
    }

    private static bool IsOnTop(MenuBox box, MenuBox other)
    {
        return box.Left < other.Right && other.Left < box.Right && box.Top < other.Bottom && other.Top < box.Bottom;
    }

    private static string ListNames(IReadOnlyList<ThingGridRule> grids)
    {
        return string.Join(", ", grids.Select(grid => $"'{grid.Name}'"));
    }
}
