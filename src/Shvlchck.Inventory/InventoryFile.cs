// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Inventory;

/// <summary>The contents of a file such as <c>inventory.json</c>: all things, and the grids in which they can be.</summary>
/// <remarks>
/// A game that needs to know more about its things, such as what boots do, keeps that in a file of its own under the same names. A game can also leave
/// this file out and make <see cref="ThingGrids"/> itself.
/// </remarks>
public sealed record InventoryFile
{
    /// <summary>Gets the format. Read the file with <see cref="Load"/>, which finds more mistakes.</summary>
    public static DataFormat<InventoryFile> Format { get; } = new(
        "inventory", version: 2, "The things of a game, and the grids of squares in which they can be, such as a bag and a chest.",
        InventoryJson.Default.InventoryFile)
    {
        AdviceForOlder = "Since version 2, the 'sentence' of a thing is called 'about'. Change the name everywhere, and then write 2 here.",
    };

    /// <summary>Gets all things, by name.</summary>
    [DataValue("Every thing, by a name of your own, such as 'red-hat'. Sorting a grid puts them into the order of this list. Saved games remember the names.")]
    public required IReadOnlyDictionary<string, InventoryThing> Things { get; init; }

    /// <summary>Gets the grids.</summary>
    [DataValue("The grids, such as a bag, a chest and what somebody wears. Code counts them from 0 in this order.")]
    public required IReadOnlyList<InventoryGrid> Grids { get; init; }

    /// <summary>Reads the file and finds the mistakes that no schema can find.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>inventory.json</c>.</param>
    /// <returns>The things and grids.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns.
    /// </exception>
    public static InventoryFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            InventoryFile file = data.Read(fileName, Format);
            string[] mistakes = [.. InventoryCheck.FindMistakes(file, data.ReadBytes(fileName)).Select(mistake => $"{fileName}, {mistake}")];

            return mistakes.Length == 0
                ? file
                : throw new ShvlchckException(InventoryErrorCodes.WrongInventory, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Gives the number of a grid, for <see cref="SquarePlace"/>.</summary>
    /// <param name="name">The name of the grid.</param>
    /// <returns>Its number, counted from 0.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such grid. The message lists those that there are.</exception>
    public int GetGridNumber(string name)
    {
        for (int grid = 0; grid < Grids.Count; grid++)
        {
            if (Grids[grid].Name == name)
            {
                return grid;
            }
        }

        throw new ArgumentException($"There is no grid '{name}'. The grids are {string.Join(", ", Grids.Select(grid => $"'{grid.Name}'"))}.", nameof(name));
    }

    /// <summary>Makes the grids, with what is in them at the beginning.</summary>
    /// <param name="isEmpty">Whether to leave them empty, such as before <see cref="ThingGrids.Restore"/>.</param>
    /// <returns>The grids.</returns>
    public ThingGrids CreateGrids(bool isEmpty = false)
    {
        ThingGrids grids = new(
            Things.Select((thing, order) => (thing.Key, Rule: new ThingRule(thing.Value.Kind, thing.Value.MostInSquare ?? 1, order)))
                .ToDictionary(thing => thing.Key, thing => thing.Rule, StringComparer.Ordinal),
            [.. Grids.Select(grid => grid.CreateRule())]);

        if (!isEmpty)
        {
            for (int grid = 0; grid < Grids.Count; grid++)
            {
                foreach ((string thing, int count) in Grids[grid].Begins ?? new Dictionary<string, int>())
                {
                    _ = grids.Add(grid, new ThingStack(thing, count));
                }
            }
        }

        return grids;
    }
}

/// <summary>One thing, for data files.</summary>
public sealed record InventoryThing
{
    /// <summary>Gets what players call it.</summary>
    [DataValue("What players call it, such as 'Red hat'.")]
    public required string Name { get; init; }

    /// <summary>Gets a sentence about it, or null.</summary>
    [DataValue("A sentence about it. Leave it out when the name says it all.")]
    public string? About { get; init; }

    /// <summary>Gets what it is, which squares can ask for.</summary>
    [DataValue("What it is, such as 'hat' or 'food'. Squares can accept only some kinds.")]
    public required string Kind { get; init; }

    /// <summary>Gets its picture, or null for a game that draws things in another way.</summary>
    [DataValue("Its picture. Leave it out when the game draws things in another way.", FileExtension = ".png")]
    public string? Picture { get; init; }

    /// <summary>Gets how many of it fit into one square, or null for one.</summary>
    [DataValue("How many of it fit into one square. Leave it out for one.", Minimum = 2, Maximum = 9999)]
    public int? MostInSquare { get; init; }
}

/// <summary>A grid of squares, for data files. It has either a number of squares that accept everything, or places for certain kinds.</summary>
public sealed record InventoryGrid
{
    /// <summary>Gets its name.</summary>
    [DataValue("Its name, such as 'bag'. Saved games remember it.")]
    public required string Name { get; init; }

    /// <summary>Gets how many squares it has that accept everything, or null when it has <see cref="Places"/>.</summary>
    [DataValue("How many squares it has that accept everything. Leave it out for a grid with 'places'.", Minimum = 1, Maximum = 1000)]
    public int? Squares { get; init; }

    /// <summary>Gets the squares that are for certain kinds, or null when it has <see cref="Squares"/>.</summary>
    [DataValue("Its squares, each for certain kinds, such as a head and two hands. Leave it out for a grid with 'squares'.")]
    public IReadOnlyList<InventoryPlace>? Places { get; init; }

    /// <summary>Gets what is in it at the beginning, with how many of each, or null for nothing.</summary>
    [DataValue("What is in it at the beginning, with how many of each. Leave it out for nothing.", Minimum = 1, Maximum = 9999)]
    public IReadOnlyDictionary<string, int>? Begins { get; init; }

    internal ThingGridRule CreateRule()
    {
        return Places is null
            ? ThingGridRule.CreateOpen(Name, Squares ?? 0)
            : new ThingGridRule(Name, [.. Places.Select(place => new SquareRule(place.Accepts, place.IsNeeded == true, place.Word))]);
    }
}

/// <summary>A square for certain kinds of things, for data files.</summary>
public sealed record InventoryPlace
{
    /// <summary>Gets the word beside it.</summary>
    [DataValue("The word beside it, such as 'Head'.")]
    public required string Word { get; init; }

    /// <summary>Gets the kinds that it accepts.</summary>
    [DataValue("The kinds of things that fit there. A hand could accept both 'sword' and 'shield'.")]
    public required IReadOnlyList<string> Accepts { get; init; }

    /// <summary>Gets whether something must always be there, or null for no.</summary>
    [DataValue("Whether something must always be there, such as a tool. Leave it out for no.")]
    public bool? IsNeeded { get; init; }
}
