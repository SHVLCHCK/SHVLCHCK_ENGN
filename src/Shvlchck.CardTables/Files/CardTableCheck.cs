// 270102_code
// 270102_documentation
using System.Text.Json.Nodes;
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>Finds the mistakes in the file of a table that its schema cannot find, such as a kind of card that has no row.</summary>
/// <remarks>It reads only the names from the file, because the library that draws the table is not there for the check command.</remarks>
internal sealed class CardTableCheck
{
    /// <summary>The looks that the table itself draws with. Pages of a game can need more.</summary>
    private static readonly string[] NeededLooks =
        ["heart", "sign", "plate", "turnGlow", "targetRing", "line", "button", "buttonRim", "buttonGlow", "message", "page"];

    private static readonly string[] LooksOfShards = ["shard", "spentShard", "emptyShard"];

    private static readonly string[] NeededColors =
    [
        "outline", "text", "life", "lifeDeep", "sign", "plate", "turnGlow", "target", "pointed", "blockLine", "button", "mainButton", "rim", "message", "refusal", "page",
    ];

    private static readonly string[] ColorsOfShards = ["empty", "spent"];

    private readonly string fileName;
    private readonly CardCatalog catalog;
    private readonly byte[] contents;
    private readonly JsonObject file;
    private readonly List<string> mistakes = [];

    private CardTableCheck(GameData data, CardCatalog catalog, string fileName)
    {
        this.fileName = fileName;
        this.catalog = catalog;
        contents = data.ReadBytes(fileName);
        file = JsonNode.Parse(SkipByteOrderMark(contents))!.AsObject();
    }

    /// <summary>Checks a file that fits its schema already.</summary>
    /// <exception cref="ShvlchckException">Thrown with every mistake in a line of its own.</exception>
    public static void Check(GameData data, CardCatalog catalog, string fileName)
    {
        CardTableCheck check = new(data, catalog, fileName);
        check.CheckNames();

        if (check.mistakes.Count > 0)
        {
            throw new ShvlchckException(CardTableErrorCodes.WrongTable, string.Join(Environment.NewLine, check.mistakes));
        }
    }

    public static string WriteName<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        string name = value.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    private static ReadOnlySpan<byte> SkipByteOrderMark(byte[] bytes)
    {
        return bytes is [0xEF, 0xBB, 0xBF, ..] ? bytes.AsSpan(3) : bytes;
    }

    private static string[] ListNames<TEnum>(TEnum without)
        where TEnum : struct, Enum
    {
        return [.. Enum.GetValues<TEnum>().Where(value => !value.Equals(without)).Select(WriteName)];
    }

    private void CheckNames()
    {
        bool hasShards = catalog.Rules.Shards is not null;
        FindMissing("looks", "look", hasShards ? [.. NeededLooks, .. LooksOfShards] : NeededLooks);
        FindMissing("colors", "color", hasShards ? [.. NeededColors, .. ColorsOfShards, .. ListGroups()] : NeededColors);
        CheckStones();
        CheckSides(hasShards);
        CheckWords("buttons", "button", TableButtonNames.Needed, [.. TableButtonNames.Needed, TableButtonNames.Leave]);
        CheckWords("refusals", "refusal", ListNames(MatchRefusal.None), ListNames(MatchRefusal.None));
        CheckWords("ends", "end", ListNames(MatchEnd.None), ListNames(MatchEnd.None));
        CheckWords("events", "event", [], [.. Enum.GetValues<MatchEventKind>().Select(WriteName)]);

        if (file["turnButtons"]!.AsArray().Count < 2)
        {
            Add(JsonPlaceFinder.FindValue(contents, "turnButtons"), "There must be at least two turnButtons, because a turn can have that many.");
        }
    }

    /// <summary>A shard has the color of its group, so each group needs one.</summary>
    private IEnumerable<string> ListGroups()
    {
        PrintedCard[] cards = [.. catalog.Cards.Where(card => !card.IsToken)];
        string? others = (string?)file["colorWithoutGroup"];

        if (others is null && cards.FirstOrDefault(card => card.Group is null) is PrintedCard card)
        {
            Add(new FilePlace(1, 1), $"The card '{card.Name}' has no group. Say with 'colorWithoutGroup' which color it has as a shard.");
        }

        return cards.Select(card => card.Group).Append(others).OfType<string>().Distinct();
    }

    private void CheckStones()
    {
        JsonArray stones = file["stones"]!.AsArray();

        if (stones.Count == 0)
        {
            Add(JsonPlaceFinder.FindValue(contents, "stones"), "There must be at least one stone, because the first one is the table itself.");
        }

        for (int index = 0; index < stones.Count; index++)
        {
            JsonObject stone = stones[index]!.AsObject();
            CheckUsed(stone, $"stones[{index}].look", "look", "looks", "look");

            foreach (string color in new[] { "color", "secondColor", "glowColor" })
            {
                CheckUsed(stone, $"stones[{index}].{color}", color, "colors", "color");
            }
        }
    }

    private void CheckUsed(JsonObject stone, string path, string value, string group, string what)
    {
        if ((string?)stone[value] is string name && !GetNames(group).Contains(name))
        {
            AddUnknown(JsonPlaceFinder.FindValue(contents, path), what, name, GetNames(group), $"'{group}'");
        }
    }

    private void CheckSides(bool hasShards)
    {
        string[] rows = [.. TableRows.List(catalog.Rules)];

        foreach (string side in new[] { "own", "other" })
        {
            CheckWords($"{side}.rows", "row", rows, rows);

            foreach (string place in new[] { side, side + "Bar" })
            {
                if (hasShards && file[place]!["shards"] is null)
                {
                    Add(JsonPlaceFinder.FindValue(contents, place), $"'{place}' needs 'shards', because the rules have shards.");
                }
            }
        }
    }

    private void CheckWords(string group, string what, IReadOnlyList<string> needed, IReadOnlyList<string> known)
    {
        FindMissing(group, what, needed);

        foreach (string name in GetNames(group).Where(name => !known.Contains(name)))
        {
            AddUnknown(JsonPlaceFinder.FindName(contents, group, name), what, name, known, what == "row" ? "the rules" : "a match");
        }
    }

    private void FindMissing(string group, string what, IEnumerable<string> needed)
    {
        string[] missing = [.. needed.Except(GetNames(group))];

        if (missing.Length > 0)
        {
            Add(JsonPlaceFinder.FindValue(contents, group), $"'{group}' has no {what} with {(missing.Length == 1 ? "the name" : "these names")}: {string.Join(", ", missing)}.");
        }
    }

    private string[] GetNames(string path)
    {
        JsonNode? found = file;

        foreach (string name in path.Split('.'))
        {
            found = found?[name];
        }

        return found is JsonObject group ? [.. group.Select(entry => entry.Key)] : [];
    }

    private void AddUnknown(FilePlace place, string what, string name, IEnumerable<string> known, string where)
    {
        Add(place, $"There is no {what} '{name}' in {where}. It has these: {string.Join(", ", known)}.");
    }

    private void Add(FilePlace place, string message)
    {
        mistakes.Add($"{fileName}, {place}: {message}");
    }
}
