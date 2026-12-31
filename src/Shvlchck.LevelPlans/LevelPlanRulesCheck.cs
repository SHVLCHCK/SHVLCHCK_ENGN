// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.LevelPlans;

/// <summary>Finds out before the first plan is made whether every number will give one.</summary>
public static class LevelPlanRulesCheck
{
    /// <summary>Finds what is wrong with the rules, or with the rooms for them. Each text is a whole sentence for whoever wrote the files.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="rooms">The rooms.</param>
    /// <returns>The mistakes, or nothing.</returns>
    public static IEnumerable<string> FindMistakes(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(rooms);
        return FindPlacedMistakes(rules, rooms).Select(mistake => mistake.Message);
    }

    /// <summary>Checks the rules in a data file, and names the line of each mistake.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, which was read before, such as <c>levels.json</c>.</param>
    /// <param name="path">The name of the value in it that has the rules, such as <c>plan</c>.</param>
    /// <param name="rules">What was read from it.</param>
    /// <param name="rooms">The rooms.</param>
    /// <exception cref="ShvlchckException">Thrown when there are mistakes. The message lists them with their lines and columns.</exception>
    public static void ThrowIfWrong(GameData data, string fileName, string path, LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(rooms);
        byte[] contents = data.ReadBytes(fileName);
        string[] mistakes =
        [
            .. FindPlacedMistakes(rules, rooms)
                .Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(contents, $"{path}.{mistake.Path}")}: {mistake.Message}"),
        ];

        if (mistakes.Length > 0)
        {
            throw new ShvlchckException(LevelPlanErrorCodes.WrongRules, string.Join(Environment.NewLine, mistakes));
        }
    }

    /// <summary>Finds each mistake together with the path of the value in the rules that it is about.</summary>
    private static IEnumerable<(string Path, string Message)> FindPlacedMistakes(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)
    {
        if (rules.Ways.Least > rules.Ways.Most)
        {
            yield return ("ways", $"In 'ways', 'least' is {rules.Ways.Least} and 'most' is only {rules.Ways.Most}.");
        }

        foreach (LevelPlanRoom room in rooms.Where(room => !rules.Kinds.ContainsKey(room.Kind)))
        {
            yield return ("kinds", $"The room '{room.Name}' has the kind '{room.Kind}', which is not one of {List(rules.Kinds.Keys)}.");
        }

        (int Level, int Row, LevelPlanRow Entry)[] rows = ListRows(rules);

        if (rows.Length == 0)
        {
            yield return ("levels", "There is no level with a row of places.");
        }

        for (int index = 0; index < rows.Length; index++)
        {
            foreach (string mistake in FindMistakes(rules, rooms, rows, index))
            {
                yield return ($"levels[{rows[index].Level}].rows[{rows[index].Row}]", $"Level {rows[index].Level + 1}, row {rows[index].Row + 1}: {mistake}");
            }
        }
    }

    /// <summary>Gives all rows of all levels, one after another.</summary>
    internal static (int Level, int Row, LevelPlanRow Entry)[] ListRows(LevelPlanRules rules)
    {
        return [.. rules.Levels.SelectMany((level, levelIndex) => level.Rows.Select((row, rowIndex) => (levelIndex, rowIndex, row)))];
    }

    internal static bool MayRepeat(LevelPlanRules rules, string kind)
    {
        return rules.Kinds[kind].MayRepeat == true;
    }

    /// <summary>Gives the kinds that a row can have after another one, in an order that does not depend on the file.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="row">The row.</param>
    /// <param name="before">The kinds in the row before it.</param>
    internal static IEnumerable<string> ListOpenKinds(LevelPlanRules rules, LevelPlanRow row, IEnumerable<string> before)
    {
        return row.Kinds
            .Where(kind => kind.Value > 0f && (MayRepeat(rules, kind.Key) || !before.Contains(kind.Key)))
            .Select(kind => kind.Key)
            .Order(StringComparer.Ordinal);
    }

    private static IEnumerable<string> FindMistakes(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms, (int Level, int Row, LevelPlanRow Entry)[] rows, int index)
    {
        (int level, _, LevelPlanRow row) = rows[index];
        string[] unknown = [.. row.Kinds.Keys.Where(kind => !rules.Kinds.ContainsKey(kind))];

        if (unknown.Length > 0)
        {
            yield return $"There is no kind '{unknown[0]}'. There are {List(rules.Kinds.Keys)}.";
            yield break;
        }

        if (index == 0 && row.Places != 1)
        {
            yield return $"It has {row.Places} places, but a plan begins at a single one. Set 'places' to 1.";
        }

        if (index + 1 < rows.Length && rows[index + 1].Entry.Places > row.Places * rules.Ways.Most)
        {
            yield return $"The next row has {rows[index + 1].Entry.Places} places, but only {row.Places * rules.Ways.Most} ways can lead there.";
        }

        // The row before may have used up every kind that must not repeat.
        IEnumerable<string> before = index == 0 ? [] : rows[index - 1].Entry.Kinds.Keys;
        string[] sure = [.. ListOpenKinds(rules, row, before.Where(rules.Kinds.ContainsKey))];

        if (!sure.Any(kind => MayRepeat(rules, kind)) && sure.Length < row.Places)
        {
            yield return $"There are {row.Places} places, but not always enough kinds for them. Add one that may repeat.";
        }

        // As many ways can lead on as the row after it has places.
        int exits = index + 1 < rows.Length ? Math.Min(rules.Ways.Most, rows[index + 1].Entry.Places) : 0;

        foreach (string kind in row.Kinds.Where(kind => kind.Value > 0f).Select(kind => kind.Key))
        {
            // Each room from which somebody can come may have to be left out.
            int needed = index > 0 && MayRepeat(rules, kind) && rows[index - 1].Entry.Kinds.ContainsKey(kind) ? rows[index - 1].Entry.Places + 1 : 1;
            int found = rooms.Count(room => room.Kind == kind && room.FitsLevel(level) && room.ExitCount >= exits);

            if (found < needed)
            {
                yield return $"It needs {needed} rooms of the kind '{kind}' with {exits} exits, but there are only {found}.";
            }
        }
    }

    private static string List(IEnumerable<string> names)
    {
        return string.Join(", ", names.Select(name => $"'{name}'"));
    }
}
