// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Finds mistakes in a battle that no schema can find, also those that only show together with the fighters.</summary>
internal sealed class BattleFileCheck
{
    /// <summary>A larger map is nearly always a mistake, and the opponent would think for too long.</summary>
    private const int MostTilesInARow = 200;

    /// <summary>A legend with one wrong character can make a hundred mistakes. The first ones are enough to see that.</summary>
    private const int MostListedMistakes = 20;

    private readonly BattleFile file;
    private readonly FightersFile fighters;
    private readonly byte[] contents;
    private readonly List<(FilePlace Place, string Message)> mistakes = [];

    private BattleFileCheck(BattleFile file, FightersFile fighters, byte[] contents)
    {
        this.file = file;
        this.fighters = fighters;
        this.contents = contents;
    }

    /// <returns>The mistakes with their places in the file. It is empty when everything is right.</returns>
    public static IReadOnlyList<string> FindMistakes(BattleFile file, FightersFile fighters, byte[] contents)
    {
        BattleFileCheck check = new(file, fighters, contents);
        check.CheckLegend();
        check.CheckRows();
        check.CheckAim();
        check.CheckArrivals();

        // Who fits where can only be said when the drawing is right.
        if (check.mistakes.Count == 0)
        {
            check.CheckPlaces();
            check.CheckSides();
        }

        return
        [
            .. check.mistakes.OrderBy(mistake => mistake.Place.Line).ThenBy(mistake => mistake.Place.Column).Take(MostListedMistakes)
                .Select(mistake => $"{mistake.Place}: {mistake.Message}"),
        ];
    }

    private void CheckLegend()
    {
        foreach ((string character, BattleTile tile) in file.Legend)
        {
            if (!IsAllowedInDrawing(character))
            {
                AddToLegend(
                    character,
                    $"'{character}' cannot be in the legend. Use exactly one character that a US keyboard has, but not a space, a double quote "
                        + "or a backslash, because those are hard to see or move the drawing out of line.");
            }

            if (tile.Fighter is string name && !fighters.Fighters.ContainsKey(name))
            {
                AddToLegend(character, DescribeUnknownFighter(name));
            }

            if (tile.Fighter is null && tile.Side is not null)
            {
                AddToLegend(character, "A tile with a 'side' needs a 'fighter' who is on that side.");
            }

            if (tile.IsClosed == true && (tile.Fighter is not null || tile.Mark is not null || tile.Steps is not null))
            {
                AddToLegend(character, "Nobody can be on a closed tile, so it can have no 'fighter', no 'mark' and no 'steps'.");
            }
        }
    }

    private void CheckRows()
    {
        if (file.Rows.Count == 0 || file.Rows[0].Length == 0)
        {
            Add("rows", "The drawing is empty. It needs at least one row with one character.");
            return;
        }

        if (file.Rows.Count > MostTilesInARow || file.Rows[0].Length > MostTilesInARow)
        {
            Add("rows", $"The map has {file.Rows[0].Length} by {file.Rows.Count} tiles. More than {MostTilesInARow} are not possible.");
            return;
        }

        for (int row = 0; row < file.Rows.Count; row++)
        {
            if (file.Rows[row].Length != file.Rows[0].Length)
            {
                mistakes.Add((
                    JsonPlaceFinder.FindCharacter(contents, "rows", row, Math.Min(file.Rows[row].Length, file.Rows[0].Length)),
                    $"This row has {file.Rows[row].Length} characters, but the first one has {file.Rows[0].Length}. All rows need the same number."));
            }

            for (int column = 0; column < file.Rows[row].Length; column++)
            {
                if (!file.Legend.ContainsKey(file.Rows[row][column].ToString()))
                {
                    mistakes.Add((
                        JsonPlaceFinder.FindCharacter(contents, "rows", row, column),
                        $"The legend does not explain '{file.Rows[row][column]}'."));
                }
            }
        }
    }

    private void CheckAim()
    {
        if (file.Aim.Kind != AimKind.KeepSafe)
        {
            if (file.Aim.Fighter is not null)
            {
                Add("aim.fighter", "Only the aim 'keepSafe' has a 'fighter'. Remove it, or use that aim.");
            }

            return;
        }

        if (file.Aim.Fighter is not string name)
        {
            Add("aim.kind", "The aim 'keepSafe' needs a 'fighter' who has to be kept safe.");
        }
        else if (!IsHeroFromTheBeginning(name))
        {
            Add("aim.fighter", $"No '{name}' is among the heroes from the beginning. Put one into the drawing.");
        }
    }

    private bool IsHeroFromTheBeginning(string name)
    {
        return file.Legend.Any(entry =>
                entry.Value.Fighter == name
                && entry.Value.Side is null or BattleSide.Heroes
                && entry.Key.Length == 1
                && file.Rows.Any(row => row.Contains(entry.Key, StringComparison.Ordinal)))
            || (file.Arrivals ?? []).Any(arrival =>
                arrival.Fighter == name && arrival.Round == 1 && arrival.Side == BattleSide.Heroes && arrival.Levels is null);
    }

    private void CheckArrivals()
    {
        string[] marks = [.. file.Legend.Values.Select(tile => tile.Mark).OfType<string>().Distinct()];

        for (int index = 0; index < (file.Arrivals?.Count ?? 0); index++)
        {
            BattleArrival arrival = file.Arrivals![index];

            if (!fighters.Fighters.ContainsKey(arrival.Fighter))
            {
                Add($"arrivals[{index}].fighter", DescribeUnknownFighter(arrival.Fighter));
            }

            if (!marks.Contains(arrival.Mark))
            {
                Add($"arrivals[{index}].mark", $"The legend has no mark '{arrival.Mark}'. The marks are {BattleMistakes.ListNames(marks)}.");
            }

            if (arrival.Round > file.Aim.LastRound)
            {
                Add($"arrivals[{index}].round", $"The battle is over after round {file.Aim.LastRound}, so nobody would come in round {arrival.Round}.");
            }

            if (arrival.Levels is { Count: 0 })
            {
                Add($"arrivals[{index}].levels", "This list is empty, so nobody would ever come. Leave 'levels' out for all levels.");
            }
        }
    }

    /// <summary>Finds those who do not fit where they begin or arrive.</summary>
    private void CheckPlaces()
    {
        BattleMap map = new(file);
        Dictionary<GridPlace, string> takenBy = [];

        foreach ((GridPlace place, BattleTile tile) in map.ListTiles())
        {
            if (tile.Fighter is not string name)
            {
                continue;
            }

            GridArea area = new(place, fighters.Fighters[name].SizeOrOne);
            FilePlace filePlace = JsonPlaceFinder.FindCharacter(contents, "rows", map.Rows - 1 - place.Row, place.Column);

            if (!map.HasRoom(area))
            {
                mistakes.Add((filePlace, $"The {name} needs {area.Size} by {area.Size} free tiles, to the right and up from here."));
                continue;
            }

            for (int index = 0; index < area.TileCount; index++)
            {
                if (!takenBy.TryAdd(area.GetTile(index), name))
                {
                    mistakes.Add((filePlace, $"The {name} would stand on the {takenBy[area.GetTile(index)]}."));
                    break;
                }
            }
        }

        for (int index = 0; index < (file.Arrivals?.Count ?? 0); index++)
        {
            BattleArrival arrival = file.Arrivals![index];
            int size = fighters.Fighters[arrival.Fighter].SizeOrOne;

            if (!map.FindMarks(arrival.Mark).Any(place => map.HasRoom(new GridArea(place, size))))
            {
                Add(
                    $"arrivals[{index}].mark",
                    $"The {arrival.Fighter} does not fit at '{arrival.Mark}'. It needs {size} by {size} open tiles, to the right and up from the mark, "
                        + "and the mark has to be in the drawing.");
            }
        }
    }

    /// <summary>Finds levels on which a side has nobody.</summary>
    private void CheckSides()
    {
        foreach (BattleLevel level in Enum.GetValues<BattleLevel>())
        {
            BattleSetup setup = new(fighters, file, level);

            foreach (BattleSide side in Enum.GetValues<BattleSide>().Where(side => setup.Fighters.All(fighter => fighter.Side != side)))
            {
                Add("rows", $"On the level '{level}', nobody is on the side '{side}'. Put somebody into the drawing or into 'arrivals'.");
                return;
            }
        }
    }

    private string DescribeUnknownFighter(string name)
    {
        return $"There is no fighter '{name}'. The fighters are {BattleMistakes.ListNames(fighters.Fighters.Keys)}.";
    }

    private void Add(string path, string message)
    {
        mistakes.Add((JsonPlaceFinder.FindValue(contents, path), message));
    }

    private void AddToLegend(string character, string message)
    {
        mistakes.Add((JsonPlaceFinder.FindName(contents, "legend", character), message));
    }

    private static bool IsAllowedInDrawing(string character)
    {
        return character.Length == 1 && character[0] is > ' ' and <= '~' and not ('"' or '\\');
    }
}
