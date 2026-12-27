// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;

namespace Shvlchck.DeepSett.Tests.Items;

/// <summary>Mistakes about items and quests are found when the game starts, and say where they are.</summary>
public sealed class ItemsCheckTests : IDisposable
{
    private readonly TemporaryDataFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("""{ "Big Key": { "kind": "key", "name": "Key", "about": "A key." } }""", "Big Key")]
    [InlineData("""{ "key": { "kind": "key", "name": "Key", "about": "A key.", "heals": 1 } }""", "must not have it")]
    [InlineData("""{ "cake": { "kind": "food", "name": "Cake", "about": "A cake." } }""", "heals")]
    public void AMistakeInAnItemIsFound(string items, string expected)
    {
        folder.Write("items.json", $$"""{ "formatVersion": 1, "items": {{items}} }""");

        Assert.Contains(expected, FindMistake(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "met-nobody": "key" }""", "met-nobody")]
    [InlineData("""{ "met-somebody": "crown" }""", "crown")]
    public void AGiftNeedsAFactOfAConversationAndAnItem(string gifts, string expected)
    {
        folder.Write("items.json", $$"""
            { "formatVersion": 1, "items": { "key": { "kind": "key", "name": "Key", "about": "A key." } }, "gifts": {{gifts}} }
            """);

        string mistake = FindMistake();

        Assert.Contains("items.json: line", mistake, StringComparison.Ordinal);
        Assert.Contains(expected, mistake, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""[]""", "at least one step")]
    [InlineData("""[{ "doneWith": [], "says": "Go." }]""", "at least one fact")]
    [InlineData("""[{ "doneWith": ["found-crown"], "says": "Go." }]""", "found-crown")]
    [InlineData(
        """[{ "doneWith": ["met-somebody"], "says": "Go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go and go." }]""",
        "lines")]
    public void AMistakeInAQuestIsFound(string steps, string expected)
    {
        folder.Write("quests.json", $$"""{ "formatVersion": 1, "main": { "name": "Quest", "steps": {{steps}}, "finished": "Done." } }""");

        string mistake = FindMistake();

        Assert.Contains("quests.json: line", mistake, StringComparison.Ordinal);
        Assert.Contains(expected, mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void TheHelpOfTheScreenMustFitInItsPanel()
    {
        folder.Change("inventory.json", "\"width\": 860", "\"width\": 400");

        Assert.Contains("wider than the panel", FindMistake(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhatLiesInAChestMustBeAnItem()
    {
        folder.DrawFindingArea(inChest: "crown", forDoor: null, buried: null, "#S..C#");

        Assert.Contains("There is no item 'crown'", FindMistake(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheMarkOfAThingToFindMustBeOnTheMap()
    {
        folder.Write("items.json", """{ "formatVersion": 1, "items": { "key": { "kind": "key", "name": "Key", "about": "A key." } } }""");
        folder.DrawFindingArea(inChest: "key", forDoor: null, buried: null, "#S...#");

        Assert.Contains("'test-chest'", FindMistake(), StringComparison.Ordinal);
    }

    private string FindMistake()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data, playerFiles: PlayerFiles.InMemory()));
        Assert.Equal("DEEPSETT1", mistake.Code);
        return mistake.Message;
    }
}
