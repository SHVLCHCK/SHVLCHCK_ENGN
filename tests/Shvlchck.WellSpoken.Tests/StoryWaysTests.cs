// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>
/// Tests what the real story promises: its length, a choice every few minutes, and endings that nobody gets by a single choice. The output of
/// <see cref="TheStoryIsAsLongAsPlanned"/> is the table in the design document.
/// </summary>
public sealed class StoryWaysTests(ITestOutputHelper output)
{
    private static readonly string[] Endings = ["honey-for-water", "a-good-secret", "deep-water"];

    [Fact]
    public void TheStoryIsAsLongAsPlanned()
    {
        int allWords = TestFiles.Game.Story.Scenes.Values
            .SelectMany(scene => scene.Conversation.Parts.Values)
            .SelectMany(part => part.Lines)
            .Sum(line => StoryWays.CountWords(line.Says));
        output.WriteLine($"All words: {allWords}. Ways: {TestWays.All.Count}, without the sentences in the last jar.");

        foreach (IGrouping<string, StoryWay> ending in TestWays.All.GroupBy(way => way.Ending))
        {
            output.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{ending.Key}: {ending.Count()} ways, {ending.Min(way => way.Words)} to {ending.Max(way => way.Words)} words, "
                    + $"{ending.Min(way => way.Seconds) / 60f:0.0} to {ending.Max(way => way.Seconds) / 60f:0.0} minutes, "
                    + $"{ending.Min(way => way.Answers.Count)} to {ending.Max(way => way.Answers.Count)} choices, "
                    + $"at most {ending.Max(way => way.LongestSecondsWithoutChoice) / 60f:0.0} minutes without one, "
                    + $"before '{ending.MaxBy(way => way.LongestSecondsWithoutChoice)!.PartAfterLongest}'"));
        }

        Assert.Equal(20_736, TestWays.All.Count);
        Assert.InRange(allWords, 6000, 8500);
        Assert.InRange(TestWays.All.Min(way => way.Words), 3000, 5000);
        Assert.InRange(TestWays.All.Max(way => way.Words), 3000, 5000);
        Assert.InRange(TestWays.All.Min(way => way.Seconds) / 60f, 25f, 40f);
        Assert.InRange(TestWays.All.Max(way => way.Seconds) / 60f, 25f, 40f);
        Assert.InRange(TestWays.All.Max(way => way.LongestSecondsWithoutChoice) / 60f, 0f, 5f);
    }

    /// <summary>
    /// An answer after which only one ending is left belongs to a question that is asked only because of earlier answers. So no ending follows
    /// from a single choice.
    /// </summary>
    [Fact]
    public void NoSingleChoiceDecidesTheEnding()
    {
        foreach (IGrouping<string, StoryWay> answer in TestWays.All
            .SelectMany(way => way.Answers.Select(answer => (Answer: answer, Way: way)))
            .GroupBy(pair => pair.Answer, pair => pair.Way, StringComparer.Ordinal))
        {
            string question = answer.Key[..answer.Key.IndexOf(':')];
            bool isAlwaysAsked = TestWays.All.All(way => way.Answers.Any(other => other.StartsWith(question + ":", StringComparison.Ordinal)));
            string[] open = [.. answer.Select(way => way.Ending).Distinct(StringComparer.Ordinal)];
            output.WriteLine($"{answer.Key} -> {string.Join(", ", open)}");
            Assert.True(open.Length >= 2 || !isAlwaysAsked, $"After '{answer.Key}' only the ending '{open[0]}' is left.");
        }
    }

    [Fact]
    public void EveryEndingHasManyWays()
    {
        Assert.All(Endings, ending => Assert.True(TestWays.All.Count(way => way.Ending == ending) * 10 >= TestWays.All.Count, ending));
    }

    /// <summary>The rules in words, checked against every way: who knows by then decides, and nothing else.</summary>
    [Fact]
    public void WhoKnowsDecidesTheEnding()
    {
        Assert.All(TestWays.All, way =>
        {
            string expected = !way.Facts.Contains("the-badger-knows") ? "deep-water"
                : way.Facts.Contains("the-village-knows") ? "honey-for-water"
                : "a-good-secret";
            Assert.Equal(expected, way.Ending);
        });
    }

    [Theory]
    [InlineData(false, "beekeeper-heard-the-promise")]
    [InlineData(false, "told-the-village")]
    [InlineData(false, "child-heard-the-secret", "told-grandmother")]
    [InlineData(true, "grandmother-heard-the-promise", "told-the-village")]
    [InlineData(true, "beekeeper-heard-the-promise", "baker-heard-the-secret")]
    [InlineData(true, "child-heard-the-secret", "told-the-village")]
    [InlineData(true, "village-heard-the-mother")]
    public void TheVillageKnowsAfterTheBadgersJarOrTwoOfThreeThings(bool expected, params string[] facts)
    {
        Assert.Equal(expected, SetFacts(facts).Contains("the-village-knows"));
    }

    [Theory]
    [InlineData(false, "fed-the-badger")]
    [InlineData(false, "told-the-badger")]
    [InlineData(true, "fed-the-badger", "told-the-badger")]
    [InlineData(true, "badger-heard-its-mother")]
    public void TheBadgerKnowsWhenItHeardOrWhenItBelieves(bool expected, params string[] facts)
    {
        Assert.Equal(expected, SetFacts(facts).Contains("the-badger-knows"));
    }

    /// <summary>Begins a story with facts, one after the other, as if parts of scenes set them.</summary>
    private static IReadOnlySet<string> SetFacts(string[] facts)
    {
        SceneFile<StageDirection> scene = new()
        {
            Title = "Test",
            Beginnings = [new ConversationWay { GoTo = "hello" }],
            Parts = new Dictionary<string, ScenePart<StageDirection>>
            {
                ["hello"] = new() { Sets = facts, Lines = [new SceneLine<StageDirection> { Says = "Hm." }], GoTo = ConversationFile.End },
            },
            Ending = "end",
        };
        StorySettings settings = new() { Cast = TestFiles.Game.Cast.ForScenes, Rules = StoryRules.All };
        return StoryProgress.Begin(new Story([StoryScene.Create("test", scene, settings.Cast)], settings)).Facts;
    }
}
