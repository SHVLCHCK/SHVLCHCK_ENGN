// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.SavedGames;

namespace Shvlchck.Quests.Tests;

/// <summary>Talking, saving, loading and talking again gives nothing twice.</summary>
public sealed class GiftsOnceTests
{
    private const string Finds = """
        {
          "formatVersion": 1,
          "things": { "cake": { "name": "Cake", "about": "Sweet.", "canBeSeveral": true } },
          "gifts": { "baker-gave-a-cake": "cake" }
        }
        """;

    private const string Talk = """
        {
          "formatVersion": 1,
          "beginnings": [ { "goTo": "hello" } ],
          "parts": {
            "hello": { "sets": ["baker-gave-a-cake"], "lines": [ { "says": "Here is a cake." } ], "goTo": "end" }
          }
        }
        """;

    [Fact]
    public void TheCakeComesOnce()
    {
        using TemporaryFolder folder = new();
        using TemporaryFolder playerFolder = new();
        File.WriteAllText(folder.PathTo("finds.json"), Finds);
        File.WriteAllText(folder.PathTo("talk.json"), Talk);
        GameData data = GameData.OpenFolder(folder.FullPath);
        FindsRules rules = FindsRules.Load(data, "finds.json");
        ConversationFile talk = data.Read("talk.json", ConversationFile.Format);
        SaveSlots slots = new(PlayerFiles.InFolder(playerFolder.FullPath), count: 1);
        GameMemory memory = new();

        for (int time = 0; time < 3; time++)
        {
            CarriedThings carried = new(rules, memory);
            Conversation conversation = new(talk, memory.HasFact, memory.AddFact);

            while (!conversation.IsOver)
            {
                conversation.GoOn();
                carried.FollowFacts();
            }

            carried.FollowFacts();
            Assert.Equal(1, carried.Count("cake"));
            slots.Save(0, memory, new SavedPlace("Test", "room.json", 1f, 1f, "up"));
            memory = new GameMemory(new SaveSlots(PlayerFiles.InFolder(playerFolder.FullPath), count: 1).GetGame(0)!);
        }
    }

    [Fact]
    public void TheConversationSaysWhichFactsItCanSet()
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("talk.json"), """
            {
              "formatVersion": 1,
              "beginnings": [ { "needs": ["was-here"], "goTo": "again" }, { "goTo": "hello" } ],
              "parts": {
                "hello": { "sets": ["was-here"], "lines": [ { "says": "Hello." } ], "goTo": "end" },
                "again": {
                  "lines": [ { "says": "You again." } ],
                  "choices": [
                    { "needs": ["found-cake"], "text": "I have a cake.", "goTo": "cake" },
                    { "text": "Bye.", "goTo": "end" }
                  ]
                },
                "cake": { "sets": ["gave-the-cake"], "lines": [ { "says": "Thank you." } ], "goTo": "end" }
              }
            }
            """);
        ConversationFile talk = GameData.OpenFolder(folder.FullPath).Read("talk.json", ConversationFile.Format);

        IReadOnlyList<FactRule> ways = talk.ListFactRules();

        Assert.Contains(ways, way => way.Needs.Count == 0 && way.Sets.SequenceEqual(["was-here"]));
        Assert.Contains(ways, way => way.Sets.SequenceEqual(["gave-the-cake"]) && way.Needs.SequenceEqual(["found-cake", "was-here"]));
    }
}
