// 261228_code
// 261228_documentation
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

    [Fact]
    public void TooManyWaysStopInsteadOfTakingForever()
    {
        Assert.Throws<InvalidOperationException>(() => StoryWays.ReadAll(TwoQuestions, new StoryWaysSettings { MostWays = 3 }));
    }
}
