// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Quests;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.StoryMaps.Tests;

/// <summary>A small story: the baker asks for something, a win far away opens the chest, and its key opens the gate.</summary>
public sealed class StoryMapsTests
{
    private const string AreaFile = "lane.json";

    private static readonly IReadOnlyDictionary<char, string> Marks = new Dictionary<char, string>
    {
        ['S'] = "start", ['B'] = "baker", ['C'] = "chest", ['G'] = "gate", ['W'] = "west",
    };

    [Fact]
    public void AStoryThatCanBeFinishedIsRight()
    {
        Check([new("west", "won-green")]);
    }

    /// <summary>Without the win nobody can open the chest, so the key and the end of the quest are out of reach.</summary>
    [Fact]
    public void AFactThatNothingSetsIsAMistakeInTheStory()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Check([]));
        Assert.Contains("won-green", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>A win counts only when the player can get to the way that leads there.</summary>
    [Fact]
    public void APlaceBehindTheLockedGateDoesNotHelp()
    {
        Assert.Throws<ShvlchckException>(() => Check([new("west", "won-green")], "########", "#S...GW#", "#.B.C###", "########"));
    }

    [Fact]
    public void ASentenceThatDoesNotFitIsAMistakeToo()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => Check([new("west", "won-green")], findSentenceMistake: _ => "it is too long"));
        Assert.Contains("too long", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SomebodyIsNearByTheEdgeOfTheirTile()
    {
        ConversationFile conversation = CreateConversation();
        StoryPerson[] people = [new("baker", new TileMark("baker", 2, 2), conversation), new("smith", new TileMark("smith", 5, 2), conversation)];

        Assert.Equal("baker", StoryPerson.FindNear(people, new Vector2(3.4f, 2.5f), withinTiles: 0.5f)?.Name);
        Assert.Equal("smith", StoryPerson.FindNear(people, new Vector2(4.6f, 2.5f), withinTiles: 0.5f)?.Name);
        Assert.Null(StoryPerson.FindNear(people, new Vector2(4f, 2.5f), withinTiles: 0.5f));
    }

    private static void Check(
        KeyValuePair<string, string>[] factsOfPlaces, params string[] rows)
    {
        Check(factsOfPlaces, _ => null, rows);
    }

    private static void Check(KeyValuePair<string, string>[] factsOfPlaces, Func<string, string?> findSentenceMistake, params string[] rows)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("finds.json"), """
            {
              "formatVersion": 1,
              "things": { "key": { "name": "Key", "about": "It fits the gate." } },
              "chests": { "chest": { "holds": { "key": 1 }, "needsFacts": ["asked", "won-green"] } },
              "doors": { "gate": { "needsThing": "key" } }
            }
            """);
        File.WriteAllText(folder.PathTo("quests.json"), """
            {
              "formatVersion": 1,
              "quests": [
                {
                  "id": "feast", "name": "The feast", "finished": "It can begin.",
                  "steps": [
                    { "doneWith": ["asked"], "says": "Talk to the baker." },
                    { "doneWith": ["opened-gate"], "says": "Open the gate." }
                  ]
                }
              ]
            }
            """);
        GameData data = GameData.OpenFolder(folder.FullPath);
        TileMap map = MarkedMaps.Read(Marks, rows.Length > 0 ? rows : ["#######", "#S...G#", "#WB.C.#", "#######"]);
        StoryCheck.ThrowIfWrong(
            new WalkArea(AreaFile, map),
            "start",
            FindsRules.Load(data, "finds.json"),
            QuestRules.Load(data, "quests.json"),
            [new StoryPerson("baker", map.Marks.Single(mark => mark.Name == "baker"), CreateConversation())],
            factsOfPlaces,
            findSentenceMistake);
    }

    private static ConversationFile CreateConversation()
    {
        return new ConversationFile
        {
            Beginnings = [new ConversationWay { GoTo = "hello" }],
            Parts = new Dictionary<string, ConversationPart>
            {
                ["hello"] = new() { Sets = ["asked"], Lines = [new ConversationLine { Who = "Baker", Says = "Help!" }], GoTo = "end" },
            },
        };
    }
}
