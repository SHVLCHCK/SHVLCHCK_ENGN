// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Quests;
using Shvlchck.SavedGames;
using Shvlchck.StoryMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for people who give and take, and for the page that shows what is to do.</summary>
public sealed class GiftStoryTests : IDisposable
{
    private readonly GuideGameData folder = new(["menu-game", "gift-story"]);
    private readonly GameMemory memory = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ACakeThatTheBakerGivesGoesToTheBeekeeper()
    {
        GiftStory story = Load();
        Assert.Empty(ListLines(story));
        Assert.Equal("baker", StoryPerson.FindNear(story.People, new Vector2(1.5f, 2.5f), withinTiles: 0.8f)?.Name);

        memory.AddFact("baker-gave-a-cake");
        ThingChange given = Assert.Single(story.Carried.FollowFacts());
        Assert.Equal("Honey cake", given.Thing.Name);
        _ = story.Quests.Step();
        Assert.Contains("Open the gate of the garden. The key is in the chest.", ListLines(story));

        Assert.Equal(OpeningOutcome.Locked, story.Places.Open("chest").Outcome);
        memory.AddFact(GiftStory.WellFact);
        Assert.Equal(OpeningOutcome.Opened, story.Places.Open("chest").Outcome);
        Assert.Equal(OpeningOutcome.Opened, story.Places.Open("garden-gate").Outcome);

        memory.AddFact("shared-the-cake");
        _ = story.Carried.FollowFacts();
        Assert.False(story.Carried.Has("honey-cake"));
        Assert.Contains(story.Quests.Step(), news => news.Kind == QuestEventKind.Finished);
        Assert.Contains("The beekeeper has the cake.", ListLines(story));
    }

    [Theory]
    [InlineData("quests.json", "Take the cake to the beekeeper.", "sentence")]
    [InlineData("finds.json", "looked-into-the-well", "fact")]
    public void AMistakeInTheStoryIsFoundWhenTheGameLoads(string fileName, string text, string kind)
    {
        string path = Path.Combine(folder.FolderPath, fileName);
        string wrong = kind == "sentence" ? string.Join(' ', Enumerable.Repeat("Take the cake to the beekeeper, who waits for it.", 20)) : "nobody-sets-this";
        File.WriteAllText(path, File.ReadAllText(path).Replace(text, wrong, StringComparison.Ordinal));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(Load);

        Assert.Contains(fileName, mistake.Message, StringComparison.Ordinal);
    }

    private GiftStory Load()
    {
        MenuStyle style = folder.Data.Read("menus.json", MenusFile.Format).Style;
        return new GiftStory(folder.Data, memory, style, Font.Load(folder.Data, style.Font, graphics: null));
    }

    private static IReadOnlyList<string> ListLines(GiftStory story)
    {
        return [.. story.CreateQuestsPage().Rows.Where(row => row.Text.EndsWith('.') && !row.Text.StartsWith("Nobody", StringComparison.Ordinal)).Select(row => row.Text)];
    }
}
