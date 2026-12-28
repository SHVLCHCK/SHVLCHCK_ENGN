// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using static Shvlchck.Scenes.Tests.TestStories;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests the measuring of every single way through a story.</summary>
public sealed class StoryWaysTests
{
    private static readonly Story TwoQuestions = Create(
        ("first", Scene(
            [To("second")],
            ("one", Ask(Line("smith", "One or two words?", Arrive), Answer("Yes", "yes"), Answer("No", "end"))),
            ("yes", Say("end", Line("smith", "Good.")) with { Sets = ["good"] }))),
        ("second", LastScene("end", ("two", Ask(Line("smith", "And now?", Arrive), Answer("Yes", "end"), Answer("Also", "end"))))));

    [Fact]
    public void EveryWayIsReadOnce()
    {
        IReadOnlyList<StoryWay> ways = StoryWays.ReadAll(TwoQuestions, new StoryWaysSettings { MeasureSeconds = line => line.Says.Length });

        Assert.Equal(4, ways.Count);
        Assert.All(ways, way => Assert.Equal("end", way.Ending));
        StoryWay longest = ways.MaxBy(way => way.Words)!;
        Assert.Equal(7, longest.Words);
        Assert.Contains("good", longest.Facts);
        Assert.Equal("one: yes", longest.Answers[0]);
        Assert.Equal("One or two words?Good.And now?".Length, longest.Seconds);
        Assert.Equal(("One or two words?".Length, "one"), ((int)longest.LongestSecondsWithoutChoice, longest.PartAfterLongest));
    }

    [Fact]
    public void ScenesThatChangeNothingCanBeLeftOut()
    {
        Assert.Equal(2, StoryWays.ReadAll(TwoQuestions, new StoryWaysSettings { ScenesWithOneAnswer = ["second"] }).Count);
    }

    /// <summary>The order of the answers decides which way is read first, and it must not matter.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACircleThatNeverClosesIsFoundInsteadOfReadForever(bool beginsWithTheCircle)
    {
        ConversationChoice[] answers = [Answer("Say it again", "again"), Answer("I see", "end")];
        Story story = Create(("scene", LastScene(
            "end",
            ("ask", Ask(Line("smith", "Clear?", Arrive), beginsWithTheCircle ? answers : [answers[1], answers[0]])),
            ("again", Say("ask", Line("smith", "Once more."))))));

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => StoryWays.ReadAll(story, new StoryWaysSettings { MostWays = int.MaxValue }));

        Assert.StartsWith("scene: parts.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACircleOverTwoScenesIsFoundToo()
    {
        Story story = Create(
            ("day", Scene([To("night")], ("sun", Say("end", Line("smith", "Day.", Arrive))))),
            ("night", Scene([To("day")], ("moon", Say("end", Line("smith", "Night.", Arrive))))));

        Assert.Throws<InvalidOperationException>(() => StoryWays.ReadAll(story));
    }

    [Fact]
    public void ACircleThatAFactClosesIsReadToItsEnd()
    {
        Story story = Create(("scene", LastScene(
            "end",
            ("ask", Ask(Line("smith", "Clear?", Arrive), Answer("Say it again", "again") with { Unless = ["heard-twice"] }, Answer("I see", "end"))),
            ("again", Say("ask", Line("smith", "Once more.")) with { Sets = ["heard-twice"] }))));

        IReadOnlyList<StoryWay> ways = StoryWays.ReadAll(story);

        Assert.Equal([3, 1], ways.Select(way => way.Answers.Count + (way.Facts.Count == 0 ? 0 : 1)).OrderDescending());
    }

    [Fact]
    public void TooManyWaysStopInsteadOfTakingForever()
    {
        Assert.Throws<InvalidOperationException>(() => StoryWays.ReadAll(TwoQuestions, new StoryWaysSettings { MostWays = 3 }));
    }
}
