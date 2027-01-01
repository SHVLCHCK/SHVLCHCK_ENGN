// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Quests;
using Shvlchck.SavedGames;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

public sealed class CellarStoryTests
{
    private static readonly string Folder = Path.Combine(SavedSchema.FindRepository(), "tests", "Shvlchck.Samples.Tests", "Guide", "cellar-game");

    [Fact]
    public void TheKeyOpensTheDoorToTheLampAndTheQuestEnds()
    {
        using GameData data = GameData.OpenFolder(Folder);
        CellarStory story = new(data, new GameMemory());
        _ = story.Step();

        // Below the door from the left, the door says that it is locked.
        Assert.Equal("The door is locked.", story.Use(new Vector2(3.6f, 1.2f)));
        Assert.Equal("Cellar key", story.Use(new Vector2(1.5f, 1.5f)));
        _ = story.Step();
        Assert.True(story.Carried.Has("cellar-key"));

        Assert.Equal("It opens.", story.Use(new Vector2(3.6f, 1.2f)));
        Assert.True(story.Places.IsOpen("cellar-door"));
        Assert.Equal("Lamp", story.Use(new Vector2(6.5f, 1.5f)));
        QuestEvent news = Assert.Single(story.Step(), one => one.Kind == QuestEventKind.Finished);

        Assert.Equal("You have the lamp.", news.Quest.Says);
    }
}
