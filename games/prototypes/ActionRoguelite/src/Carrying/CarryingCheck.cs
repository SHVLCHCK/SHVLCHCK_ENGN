// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>Finds the mistakes in <c>items.json</c> and <c>inventory.json</c> that their formats cannot find, such as boots that change nothing.</summary>
internal static class CarryingCheck
{
    /// <summary>Checks the files.</summary>
    /// <exception cref="ShvlchckException">Thrown for the first mistake.</exception>
    public static void ThrowIfWrong(FindsRules finds, ItemsFile items, InventoryFile inventory, HeroineFile heroine, UpgradesFile upgrades)
    {
        if (FindMistakeOfItems(finds, items, inventory, heroine, upgrades) is string mistake)
        {
            throw DataMistake.In(ItemsFile.FileName, mistake);
        }

        if (FindMistakeOfInventory(items, inventory) is string wrong)
        {
            throw DataMistake.In(InventoryFile.FileName, wrong);
        }
    }

    private static string? FindMistakeOfItems(
        FindsRules finds, ItemsFile items, InventoryFile inventory, HeroineFile heroine, UpgradesFile upgrades)
    {
        if (finds.Things.Keys.FirstOrDefault(name => !items.Items.ContainsKey(name)) is string missing)
        {
            return $"'items' needs '{missing}', because {finds.FileName} has it.";
        }

        if (new[] { CarryingRules.Brick, CarryingRules.Cake }.FirstOrDefault(name => !items.Items.ContainsKey(name)) is string needed)
        {
            return $"'items' needs '{needed}'.";
        }

        return FindMistakeOfHands("tool", [.. heroine.Tools.Select(tool => tool.Name)], items, item => item.Tool)
            ?? FindMistakeOfHands("jar", [.. heroine.Jars.Select(jar => jar.Name)], items, item => item.Jar)
            ?? items.Items
                .Select(item => FindMistake(item.Key, item.Value, finds, inventory, upgrades) is string mistake ? $"items.{item.Key}: {mistake}" : null)
                .FirstOrDefault(mistake => mistake is not null);
    }

    /// <summary>Every tool and every jar is exactly one thing, or she could lose it, or have it twice.</summary>
    private static string? FindMistakeOfHands(string word, string[] names, ItemsFile items, Func<ItemEntry, string?> getName)
    {
        foreach (string name in names)
        {
            int count = items.Items.Values.Count(item => getName(item) == name);

            if (count != 1)
            {
                return $"The {word} '{name}' of {HeroineFile.FileName} needs exactly one thing with \"{word}\": \"{name}\", but there are {count}.";
            }
        }

        return items.Items.FirstOrDefault(item => getName(item.Value) is string name && !names.Contains(name)) is { Key: string thing, Value: ItemEntry entry }
            ? $"items.{thing}: There is no {word} '{getName(entry)}' in {HeroineFile.FileName}. There are: {string.Join(", ", names)}."
            : null;
    }

    private static string? FindMistake(string name, ItemEntry item, FindsRules finds, InventoryFile inventory, UpgradesFile upgrades)
    {
        if (!finds.Things.TryGetValue(name, out Shvlchck.Finds.ThingEntry? thing))
        {
            return $"There is no such thing in {finds.FileName}. Add it there with its name and a sentence.";
        }

        if (thing.CanBeSeveral == true != item.MostInSquare is not null)
        {
            return $"'mostInSquare' and 'canBeSeveral' in {finds.FileName} belong together. Give it both or none.";
        }

        bool isWorn = inventory.Worn.Any(place => place.Accepts.Contains(item.Kind));

        if (isWorn && item.MostInSquare is not null)
        {
            return "There is only one of each thing that she wears, so leave out 'mostInSquare'.";
        }

        if (!isWorn && (item.Changes is not null || item.Tool is not null || item.Jar is not null))
        {
            return $"It only does something while she wears it, but no place in {InventoryFile.FileName} accepts the kind '{item.Kind}'.";
        }

        if (isWorn && item is { Changes: null, Tool: null, Jar: null })
        {
            return "It does nothing. Give it 'changes', or make it a 'tool' or a 'jar'.";
        }

        return FindMistakeOfChanges(name, item.Changes ?? [], upgrades);
    }

    private static string? FindMistakeOfChanges(string name, IReadOnlyList<NumberChange> changes, UpgradesFile upgrades)
    {
        if (changes.FirstOrDefault(change => !upgrades.Numbers.ContainsKey(change.Number)) is NumberChange unknown)
        {
            return $"There is no number '{unknown.Number}'. The numbers in {UpgradesFile.FileName} are: {string.Join(", ", upgrades.Numbers.Keys)}.";
        }

        if (changes.Count == 0)
        {
            return null;
        }

        IReadOnlyDictionary<string, NumberResult> numbers = NumberCounter.Count(
            upgrades.Numbers, [new NumberSource(name, UpgradeMath.WornGroup, 1, changes)]);
        return changes.FirstOrDefault(change => numbers[change.Number].Value == numbers[change.Number].Start) is NumberChange idle
            ? $"The change of '{idle.Number}' does nothing. Give it an 'add' other than 0 or a 'times' other than 1, within the limits of the number."
            : null;
    }

    private static string? FindMistakeOfInventory(ItemsFile items, InventoryFile inventory)
    {
        IEnumerable<string> kinds = items.Items.Values.Select(item => item.Kind).Distinct();

        if (inventory.Worn.SelectMany(place => place.Accepts).FirstOrDefault(kind => !kinds.Contains(kind)) is string unknown)
        {
            return $"No thing in {ItemsFile.FileName} is of the kind '{unknown}'. The kinds are: {string.Join(", ", kinds)}.";
        }

        if (inventory.StartsWearing.Concat(inventory.StartsWith.Keys).FirstOrDefault(name => !items.Items.ContainsKey(name)) is string stranger)
        {
            return $"There is no thing '{stranger}' in {ItemsFile.FileName}.";
        }

        // Every kind of hand thing has one place.
        foreach (string kind in items.Items.Values.Where(item => item.Tool is not null || item.Jar is not null).Select(item => item.Kind).Distinct())
        {
            // She always holds a tool. A jar comes only with the beehives.
            bool isTool = items.Items.Values.Any(item => item.Kind == kind && item.Tool is not null);

            if (inventory.Worn.Count(place => place.Accepts.Contains(kind)) != 1
                || (isTool && inventory.Worn.First(place => place.Accepts.Contains(kind)).IsNeeded != true))
            {
                return $"'worn' needs exactly one place that accepts '{kind}'" + (isTool ? ", with \"isNeeded\": true." : ".");
            }
        }

        ThingGrids start = new(
            items.Items.Select((item, order) => (item.Key, Rule: new ThingRule(item.Value.Kind, item.Value.MostInSquare ?? 1, order)))
                .ToDictionary(item => item.Key, item => item.Rule),
            [
                GridRule.CreateOpen("bag", inventory.BagSquares),
                new GridRule("worn", [.. inventory.Worn.Select(place => new SquareRule(place.Accepts, place.IsNeeded == true))]),
            ]);

        if (inventory.StartsWearing.FirstOrDefault(name => start.Add(1, new ThingStack(name)) != MoveAnswer.Done) is string tooMuch)
        {
            return $"startsWearing: There is no free place for '{tooMuch}'.";
        }

        if (inventory.StartsWith.FirstOrDefault(thing => start.Add(0, new ThingStack(thing.Key, thing.Value)) != MoveAnswer.Done) is { Key: string left })
        {
            return $"startsWith: There is no room in the bag for '{left}'.";
        }

        if (inventory.Worn.Where((place, square) => place.IsNeeded == true && start.GetSquares(1)[square].IsEmpty).FirstOrDefault() is WornPlace empty)
        {
            return $"startsWearing: '{empty.Word}' must never be empty, so she needs something there at the beginning.";
        }

        return inventory.StartsWearing.Intersect(inventory.StartsWith.Keys).FirstOrDefault() is string twice
            ? $"She has '{twice}' twice at the beginning."
            : null;
    }
}
