// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Items;

namespace Shvlchck.DeepSett.Tests.Items;

/// <summary>What the quest page says, also when a player does things in another order than expected.</summary>
public sealed class QuestPageTests
{
    private static readonly QuestEntry Quest = new()
    {
        Name = "Water",
        Steps =
        [
            new QuestStep { DoneWith = ["met-the-baker"], Says = "Talk to the baker." },
            new QuestStep { DoneWith = ["found-key"], Says = "Get the key." },
            new QuestStep { DoneWith = ["found-bucket"], Says = "Get the bucket." },
            new QuestStep { DoneWith = ["baker-has-it"], Says = "Bring it." },
        ],
        Finished = "Done.",
    };

    public static TheoryData<string[], string> OrdersOfFinding => new()
    {
        { [], "Talk to the baker." },
        { ["met-the-baker"], "Get the key." },
        { ["met-the-baker", "found-key"], "Get the bucket." },
        { ["found-bucket"], "Talk to the baker." },
        { ["found-bucket", "found-key"], "Talk to the baker." },
        { ["found-bucket", "met-the-baker"], "Get the key." },
        { ["found-bucket", "found-key", "met-the-baker"], "Bring it." },
        { ["baker-has-it", "found-bucket", "found-key", "met-the-baker"], "Done." },
    };

    [Theory]
    [MemberData(nameof(OrdersOfFinding))]
    public void ThePageSaysTheFirstStepThatIsNotDone(string[] facts, string expected)
    {
        Assert.Equal(expected, QuestPage.FindNextThing(Quest, facts.Contains));
    }

    [Fact]
    public void AStepWithSeveralFactsNeedsAllOfThem()
    {
        QuestEntry quest = Quest with { Steps = [new QuestStep { DoneWith = ["one", "two"], Says = "Both." }] };

        Assert.Equal("Both.", QuestPage.FindNextThing(quest, fact => fact == "one"));
        Assert.Equal("Done.", QuestPage.FindNextThing(quest, _ => true));
    }

    [Theory]
    [InlineData(new string[0], null)]
    [InlineData(new[] { "asked" }, "Talk to the baker.")]
    [InlineData(new[] { "found-key" }, "Talk to the baker.")]
    public void AQuestShowsOnceItWasAskedForOrOneOfItsStepsIsDone(string[] facts, string? expected)
    {
        QuestEntry quest = Quest with { StartsWith = ["asked"] };

        Assert.Equal(expected, QuestPage.FindNextThing(quest, facts.Contains));
    }
}
