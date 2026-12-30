// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>Finds what is wrong inside <c>finds.json</c>, without a map.</summary>
internal static class FindsFileCheck
{
    private const string ThingsGroup = "things";
    private const string ChestsGroup = "chests";
    private const string DoorsGroup = "doors";

    public static IEnumerable<string> FindMistakes(FindsRules rules)
    {
        return FindWrongThings(rules)
            .Concat(rules.Chests.SelectMany(chest => FindWrongChest(rules, chest.Key, chest.Value)))
            .Concat(rules.Doors.SelectMany(door => FindWrongLock(rules, DoorsGroup, door.Key, door.Value)))
            .Concat(rules.Doors.Keys.Where(rules.Chests.ContainsKey).Select(name => rules.Describe(
                DoorsGroup, name, $"'{name}' is a chest and a door. Give one of them another name.")))
            .Concat(FindWrongGifts(rules, "gifts", rules.Gifts))
            .Concat(FindWrongGifts(rules, "takes", rules.Takes));
    }

    private static IEnumerable<string> FindWrongThings(FindsRules rules)
    {
        foreach (string thing in rules.Things.Keys.Where(name => !FindsRules.IsPossibleName(name)))
        {
            yield return rules.Describe(
                ThingsGroup, thing, $"A thing cannot have the name '{thing}'. Use {FindsRules.NamePatternMeaning}.");
        }
    }

    private static IEnumerable<string> FindWrongChest(FindsRules rules, string name, ChestEntry chest)
    {
        if (chest.Holds is not { Count: > 0 } && chest.Sets is not { Count: > 0 })
        {
            yield return rules.Describe(ChestsGroup, name, $"The chest '{name}' holds nothing and sets nothing. Give it 'holds' or 'sets'.");
        }

        foreach (string thing in (chest.Holds ?? new Dictionary<string, int>()).Keys.Where(thing => !rules.Things.ContainsKey(thing)))
        {
            yield return rules.Describe(ChestsGroup, name, DescribeUnknown(rules, thing));
        }

        foreach ((string thing, int count) in chest.Holds ?? new Dictionary<string, int>())
        {
            if (count > 1 && rules.Things.TryGetValue(thing, out ThingEntry? entry) && entry.CanBeSeveral != true)
            {
                yield return rules.Describe(
                    ChestsGroup, name, $"The chest holds {count} of '{thing}', of which only one can be carried. Set 'canBeSeveral' of the thing.");
            }
        }

        foreach (string mistake in FindWrongLock(rules, ChestsGroup, name, chest))
        {
            yield return mistake;
        }
    }

    private static IEnumerable<string> FindWrongLock(FindsRules rules, string group, string name, LockEntry entry)
    {
        if (!FindsRules.IsPossibleName(name))
        {
            yield return rules.Describe(group, name, $"'{name}' cannot be a name. Use {FindsRules.NamePatternMeaning}.");
        }

        if (entry.NeedsThing is string thing && !rules.Things.ContainsKey(thing))
        {
            yield return rules.Describe(group, name, DescribeUnknown(rules, thing));
        }

        if (entry.UsesItUp == true && entry.NeedsThing is null)
        {
            yield return rules.Describe(group, name, $"'{name}' has 'usesItUp', but no 'needsThing'. Add the thing that is used up.");
        }

        if (entry.UsesItUp == true && entry.NeedsThing is string used
            && rules.Things.TryGetValue(used, out ThingEntry? usedEntry) && usedEntry.CanBeSeveral != true)
        {
            yield return rules.Describe(
                group, name, $"'{name}' uses up '{used}', so set 'canBeSeveral' of that thing. Keys that are used up are collected.");
        }
    }

    private static IEnumerable<string> FindWrongGifts(FindsRules rules, string group, IReadOnlyDictionary<string, string> gifts)
    {
        foreach ((string fact, string thing) in gifts)
        {
            if (!FindsRules.IsPossibleName(fact))
            {
                yield return rules.Describe(group, fact, $"'{fact}' cannot be a fact. Use {FindsRules.NamePatternMeaning}.");
            }

            if (!rules.Things.TryGetValue(thing, out ThingEntry? entry))
            {
                yield return rules.Describe(group, fact, DescribeUnknown(rules, thing));
            }
            else if (group == "takes" && entry.CanBeSeveral != true)
            {
                yield return rules.Describe(group, fact, $"'{thing}' is taken away, so set 'canBeSeveral' of that thing.");
            }
        }
    }

    private static string DescribeUnknown(FindsRules rules, string thing)
    {
        return $"There is no thing '{thing}'. The things are {string.Join(", ", rules.Things.Keys)}.";
    }
}
