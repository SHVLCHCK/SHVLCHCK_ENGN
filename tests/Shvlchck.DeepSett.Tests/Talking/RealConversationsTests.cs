// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;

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

        IEnumerable<string> hints = AreasFile.Read(data).Areas.Select(area => data.Read(area, AreaFile.Format).HoneyguideSays).OfType<string>();
        Assert.Equal(
            data.FileNames.Where(name => name.StartsWith("conversations/", StringComparison.Ordinal)).Order(StringComparer.Ordinal),
            files.Talk.Conversations.Values.Concat(hints).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryVillagerSaysSomethingNewTheNextTime()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);

        GameFiles files = GameFiles.Read(data, stepsPerSecond: 60);

        Assert.All(files.Pictures.Villagers, villager =>
        {
            ConversationFile file = files.Conversations[villager];
            HashSet<string> facts = [];
            string first = Begin(file, facts).Line!.Says;
            Assert.NotEqual(first, Begin(file, facts).Line!.Says);
        });
    }

    [Fact]
    public void TheGrandmotherNoticesThatSheWasInTheForest()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        ConversationFile file = GameFiles.Read(data, stepsPerSecond: 60).Conversations["grandmother"];
        HashSet<string> facts = ["met-the-grandmother", "heard-the-story", "visited-forest-path"];

        Assert.Contains("leaves in your hair", Begin(file, facts).Line!.Says, StringComparison.Ordinal);
        Assert.DoesNotContain("leaves in your hair", Begin(file, facts).Line!.Says, StringComparison.Ordinal);
    }

    [Fact]
    public void AllVillagersOfTheVillageAndTheBirdCanBeReached()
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

        Assert.Equal(files.Pictures.Villagers.Append(AreaMark.Honeyguide).Order(StringComparer.Ordinal), reached.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AfterGrandmothersStoryTheBakerAndTheBeekeeperHelp()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        IReadOnlyDictionary<string, ConversationFile> conversations = GameFiles.Read(data, stepsPerSecond: 60).Conversations;
        HashSet<string> facts = ["heard-the-story"];

        Assert.Contains("honey cake", Begin(conversations["baker"], facts).Line!.Says, StringComparison.Ordinal);
        Assert.Contains("little bird", Begin(conversations["beekeeper"], facts).Line!.Says, StringComparison.Ordinal);
        Assert.Superset(new HashSet<string> { "baker-gave-a-cake", "told-about-the-bird" }, facts);
    }

    /// <summary>Whoever does not know what to do next can ask the bird, which says something else in each area.</summary>
    [Theory]
    [InlineData("areas/village.json", "old woman")]
    [InlineData("areas/village.json", "forest gate", "heard-the-story", "smith-gave-the-key")]
    [InlineData("areas/forest-path.json", "north along the path")]
    [InlineData("areas/forest-path.json", "flies south", "heard-of-the-comb")]
    [InlineData("areas/old-grove.json", "oldest tree")]
    [InlineData("areas/old-grove.json", "ring of stones", "found-root-key")]
    [InlineData("areas/burrow.json", "to the east")]
    [InlineData("areas/burrow.json", "looks north", "found-deep-key")]
    [InlineData("areas/badger-den.json", "soft ground")]
    [InlineData("areas/badger-den.json", "The badger is gone", "badger-driven-off")]
    public void TheHoneyguideSaysWhereToGoNext(string area, string expected, params string[] facts)
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        ConversationFile file = GameFiles.Read(data, stepsPerSecond: 60, area).Conversations[AreaMark.Honeyguide];

        Assert.Contains(expected, Begin(file, [.. facts]).Line!.Says, StringComparison.Ordinal);
    }

    [Fact]
    public void AnExportedGameHasTheConversationsToo()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(
            start => new DeepSettGame(start), playerFiles: PlayerFiles.InMemory(), isExported: true);
        game.Play("press menu-select");
        Assert.Contains("\"isTalking\": false", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    /// <summary>Begins a conversation that uses a set of facts.</summary>
    private static Conversation Begin(ConversationFile file, HashSet<string> facts)
    {
        return new Conversation(file, facts.Contains, fact => facts.Add(fact));
    }
}
