// 261230_code
// 261230_documentation
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Quests.Tests;

/// <summary>The formats, tried on Deep Sett, on a choice and on a dungeon. See the README in the folder of the trials.</summary>
public sealed class TrialsTests
{
    private static readonly string Repository = SavedSchema.FindRepository();
    private static readonly string Trials = Path.Combine(Repository, "tests", "Shvlchck.Quests.Tests", "Trials");
    private static readonly string DeepSett = Path.Combine(Repository, "games", "prototypes", "DeepSett", "src", "data");

    [Fact]
    public void DeepSettCanBeFinished()
    {
        (FindsCheckResult result, QuestRules quests) = CheckDeepSett(Path.Combine(Trials, "deep-sett"));

        Assert.Empty(result.Mistakes);
        Assert.Empty(quests.FindMistakes(result.Facts));
        Assert.Contains("finished-the-heartroot", result.Facts);
        Assert.Contains("finished-grandmothers-comb", result.Facts);
        Assert.Equal(2, result.Hints.Count);
    }

    [Theory]
    [InlineData("chests", "root-hoard", "root-key")]
    [InlineData("chests", "deep-chest", "deep-key")]
    [InlineData("chests", "hollow-hoard", "golden-comb")]
    [InlineData("chests", "deep-hoard", "amber-comb")]
    [InlineData("gifts", "smith-gave-the-key", "gate-key")]
    public void DeepSettWithAKeyOrACombTakenOutNamesThePlace(string group, string entry, string thing)
    {
        using TemporaryFolder folder = new();
        JsonNode finds = JsonNode.Parse(File.ReadAllText(Path.Combine(Trials, "deep-sett", "finds.json")))!;
        Assert.True(finds[group]!.AsObject().Remove(entry));
        File.WriteAllText(folder.PathTo("finds.json"), finds.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Copy(Path.Combine(Trials, "deep-sett", "quests.json"), folder.PathTo("quests.json"));

        (FindsCheckResult result, QuestRules quests) = CheckDeepSett(folder.FullPath);
        string[] mistakes = [.. result.Mistakes, .. quests.FindMistakes(result.Facts)];

        Assert.Contains(mistakes, mistake => mistake.Contains($"'{thing}'", StringComparison.Ordinal));
        Assert.All(mistakes, mistake => Assert.Matches(@"^(finds|quests)\.json, line \d+, column \d+: ", mistake));
    }

    [Theory]
    [InlineData("village-chest")]
    [InlineData("last-chest")]
    public void AHoneyCakeChestTakenOutIsNoMistakeBecauseNothingNeedsCakes(string chest)
    {
        using TemporaryFolder folder = new();
        JsonNode finds = JsonNode.Parse(File.ReadAllText(Path.Combine(Trials, "deep-sett", "finds.json")))!;
        Assert.True(finds["chests"]!.AsObject().Remove(chest));
        File.WriteAllText(folder.PathTo("finds.json"), finds.ToJsonString());
        File.Copy(Path.Combine(Trials, "deep-sett", "quests.json"), folder.PathTo("quests.json"));

        Assert.Empty(CheckDeepSett(folder.FullPath).Result.Mistakes);
    }

    [Fact]
    public void TheChoiceCanBeFinishedEitherWayAndCanFail()
    {
        QuestRules quests = QuestRules.Load(GameData.OpenFolder(Path.Combine(Trials, "choice")), "quests.json");

        foreach (string way in (string[])["mended-the-bridge", "found-the-ford"])
        {
            HashSet<string> facts = ["asked-by-the-miller", way, "reached-the-mill", "flour-spoiled", "finished-to-the-mill"];
            Assert.Empty(quests.FindMistakes(facts));
        }

        Assert.Contains(
            "Step 1 of the quest 'to-the-mill'",
            string.Join('\n', quests.FindMistakes(new HashSet<string> { "asked-by-the-miller", "reached-the-mill", "flour-spoiled" })),
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheDungeonCannotGetStuckAsItIsDrawn()
    {
        FindsCheckResult result = CheckDungeon("""{ "holds": { "small-key": 1 } }""");

        Assert.Empty(result.Mistakes);
        Assert.Contains("found-the-crown", result.Facts);
    }

    [Fact]
    public void TheDungeonWithOnlyOneSmallKeyCanGetStuck()
    {
        FindsCheckResult result = CheckDungeon("""{ "sets": ["nothing-here"] }""");

        Assert.Contains("can get stuck", Assert.Single(result.Mistakes), StringComparison.Ordinal);
    }

    private static FindsCheckResult CheckDungeon(string westChest)
    {
        using TemporaryFolder folder = new();
        JsonNode finds = JsonNode.Parse(File.ReadAllText(Path.Combine(Trials, "dungeon", "finds.json")))!;
        finds["chests"]!["west-chest"] = JsonNode.Parse(westChest);
        File.WriteAllText(folder.PathTo("finds.json"), finds.ToJsonString());
        Dictionary<char, string> marks = new()
        {
            ['S'] = "start",
            ['1'] = "first-chest",
            ['2'] = "west-chest",
            ['3'] = "east-chest",
            ['C'] = "crown-chest",
            ['W'] = "west-door",
            ['E'] = "east-door",
            ['G'] = "gold-door",
        };

        // Behind the west door is a second small key, and behind the east door the large key for the crown.
        TileMap map = MarkedMaps.Read(
            marks,
            "###########",
            "#2..#C#..3#",
            "#...#G#...#",
            "#W###.###E#",
            "#....S....#",
            "######1####",
            "###########");

        return FindsCheck.Walk(
            FindsRules.Load(GameData.OpenFolder(folder.FullPath), "finds.json"),
            new FindsWorld([new WalkArea("dungeon.json", map)], new MarkInArea("dungeon.json", "start"))
            {
                Goals = ["found-the-crown"],
            });
    }

    /// <summary>Walks through Deep Sett's areas and conversations with the finds and quests of a folder.</summary>
    private static (FindsCheckResult Result, QuestRules Quests) CheckDeepSett(string folder)
    {
        GameData trial = GameData.OpenFolder(folder);
        FindsRules finds = FindsRules.Load(trial, "finds.json");
        QuestRules quests = QuestRules.Load(trial, "quests.json");
        GameData game = GameData.OpenFolder(DeepSett);
        List<WalkArea> areas = [];
        List<FactSource> sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))];
        Dictionary<string, List<string>> talkers = [];

        foreach (string file in (string[])["village", "forest-path", "old-grove", "hollow", "burrow", "badger-den"])
        {
            string areaPath = $"areas/{file}.json";
            WalkArea area = ReadArea(areaPath);
            areas.Add(area);

            foreach (string mark in area.Map.Marks.Select(mark => mark.Name).Distinct())
            {
                string conversation = mark == "honeyguide" ? $"conversations/honeyguide-{file}.json" : $"conversations/{mark}.json";

                if (File.Exists(Path.Combine(DeepSett, conversation)))
                {
                    MarkInArea at = new(areaPath, mark);
                    sources.AddRange(game.Read(conversation, ConversationFile.Format).ListFactRules().Select(rule => new FactSource(rule) { At = at }));
                }
            }
        }

        // What only the code of the game does.
        sources.Add(Happens("visited-forest-path", "areas/forest-path.json", "from-village"));
        sources.Add(Happens("visited-old-grove", "areas/old-grove.json", "from-path"));
        sources.Add(Happens("visited-burrow", "areas/burrow.json", "from-grove"));
        sources.Add(Happens("visited-badger-den", "areas/badger-den.json", "from-burrow"));
        sources.Add(Happens("badger-driven-off", "areas/badger-den.json", "from-burrow"));

        FindsCheckResult result = FindsCheck.Walk(finds, new FindsWorld(areas, new MarkInArea("areas/village.json", "start"))
        {
            Sources = sources,
            Goals = [.. quests.Quests.Select(quest => QuestRules.GetFinishedFact(quest.Id))],
        });

        return (result, quests);
    }

    private static FactSource Happens(string fact, string area, string mark)
    {
        return new FactSource(new FactRule([], [fact])) { At = new MarkInArea(area, mark) };
    }

    /// <summary>Reads the map and the ways out of an area of Deep Sett. Earth can be dug there, so it counts as open ground.</summary>
    private static WalkArea ReadArea(string areaPath)
    {
        using JsonDocument file = JsonDocument.Parse(File.ReadAllText(Path.Combine(DeepSett, areaPath)));
        JsonElement map = file.RootElement.GetProperty("map");
        string[] rows = [.. map.GetProperty("rows").EnumerateArray().Select(row => row.GetString()!)];
        TileShape[,] shapes = new TileShape[rows[0].Length, rows.Length];
        List<TileMark> marks = [];

        for (int index = 0; index < rows.Length; index++)
        {
            int row = rows.Length - 1 - index;

            for (int column = 0; column < rows[index].Length; column++)
            {
                JsonElement tile = map.GetProperty("legend").GetProperty(rows[index][column].ToString());
                string? mark = tile.TryGetProperty("mark", out JsonElement name) ? name.GetString() : null;
                bool isSolid = tile.GetProperty("shape").GetString() == "solid" && mark is not ("covered" or "earth-heap");
                shapes[column, row] = isSolid ? TileShape.Solid : TileShape.Empty;

                if (mark is not null)
                {
                    marks.Add(new TileMark(mark, column, row));
                }
            }
        }

        Dictionary<string, MarkInArea> exits = file.RootElement.TryGetProperty("exits", out JsonElement ways)
            ? ways.EnumerateObject().ToDictionary(
                way => way.Name,
                way => new MarkInArea(way.Value.GetProperty("leadsTo").GetString()!, way.Value.GetProperty("place").GetString()!))
            : [];

        return new WalkArea(areaPath, new TileMap(shapes, marks) { IsSolidAboveAndBelow = true }) { Exits = exits };
    }
}
