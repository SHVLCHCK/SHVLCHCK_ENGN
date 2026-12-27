// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Talking;

namespace Shvlchck.DeepSett.Tests.Talking;

/// <summary>The conversations of the real game.</summary>
public sealed class RealConversationsTests
{
    /// <summary>Reading the files also checks all of them.</summary>
    [Fact]
    public void EveryConversationIsRightAndUsed()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);

        GameFiles files = GameFiles.Read(data, stepsPerSecond: 60);

        Assert.Equal(
            data.FileNames.Where(name => name.StartsWith("conversations/", StringComparison.Ordinal)).Order(StringComparer.Ordinal),
            files.Talk.Conversations.Values.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryVillagerSaysSomethingNewTheNextTime()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);

        Assert.All(GameFiles.Read(data, stepsPerSecond: 60).Conversations.Values, file =>
        {
            HashSet<string> facts = [];
            string first = TestConversations.Begin(file, facts).Line!.Says;
            Assert.NotEqual(first, TestConversations.Begin(file, facts).Line!.Says);
        });
    }

    [Fact]
    public void TheGrandmotherNoticesThatSheWasInTheForest()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        ConversationFile file = GameFiles.Read(data, stepsPerSecond: 60).Conversations["grandmother"];
        HashSet<string> facts = ["met-the-grandmother", "visited-forest"];

        Assert.Contains("the forest", TestConversations.Begin(file, facts).Line!.Says, StringComparison.Ordinal);
        Assert.DoesNotContain("the forest", TestConversations.Begin(file, facts).Line!.Says, StringComparison.Ordinal);
    }

    [Fact]
    public void AllVillagersOfTheVillageCanBeReached()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        GameFiles files = GameFiles.Read(data, stepsPerSecond: 60, "areas/village.json");
        HashSet<string> reached = [];
        HashSet<(int Column, int Row)> known = [((int)files.Area.Start.X, (int)files.Area.Start.Y)];
        Queue<(int Column, int Row)> toVisit = new(known);

        while (toVisit.TryDequeue(out (int Column, int Row) tile))
        {
            Vector2 feet = new(tile.Column + 0.5f, tile.Row + 0.3f);

            if (files.Area.FindVillagerNear(Games.DeepSett.Fighting.GroundBox.At(feet, files.Rules.Walk.Box), files.Talk.StartsWithinTiles) is VillagerPlace villager)
            {
                reached.Add(villager.Mark);
            }

            foreach ((int column, int row) in new[] { (tile.Column + 1, tile.Row), (tile.Column - 1, tile.Row), (tile.Column, tile.Row + 1), (tile.Column, tile.Row - 1) })
            {
                if (files.Area.Map.Contains(column, row) && files.Area.Map.GetShape(column, row) == TileMaps.TileShape.Empty && known.Add((column, row)))
                {
                    toVisit.Enqueue((column, row));
                }
            }
        }

        Assert.Equal(files.Pictures.Villagers.Order(StringComparer.Ordinal), reached.Order(StringComparer.Ordinal));
    }

    /// <summary>The baker by the houses and the beekeeper by the pond change what the other one says.</summary>
    [Fact]
    public void TheBakerAndTheBeekeeperKnowAboutEachOther()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        IReadOnlyDictionary<string, ConversationFile> conversations = GameFiles.Read(data, stepsPerSecond: 60).Conversations;
        HashSet<string> facts = [];
        TestConversations.Begin(conversations["baker"], facts);

        Conversation beekeeper = TestConversations.Begin(conversations["beekeeper"], facts);
        beekeeper.GoOn();
        Assert.Contains("The baker sent me.", beekeeper.Choices.Select(choice => choice.Text));

        Assert.Contains("beehives", TestConversations.Begin(conversations["baker"], facts).Line!.Says, StringComparison.Ordinal);
    }

    [Fact]
    public void AnExportedGameHasTheConversationsToo()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(
            start => new DeepSettGame(start), playerFiles: PlayerFiles.InMemory(), isExported: true);
        game.Play("press menu-select");
        Assert.Contains("\"isTalking\": false", game.GetState().ToJson(), StringComparison.Ordinal);
    }
}
