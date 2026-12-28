// 261228_code
// 261228_documentation
using System.Diagnostics;
using Shvlchck.Conversations;
using static Shvlchck.Scenes.Tests.TestStories;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests the reader that tries every way through a story, with small stories that have mistakes.</summary>
public sealed class StoryExplorerTests
{
    [Fact]
    public void ScenesThatLeadToEachOtherForeverAreFound()
    {
        Story story = Create(
            ("day", Scene([To("night")], ("sun", Ask(Line("smith", "Work?", Arrive), Answer("Yes", "end"), Answer("No", "end"))))),
            ("night", Scene([To("day")], ("moon", Say("end", Line("smith", "Sleep.", Arrive))))));

        IReadOnlyList<string> mistakes = StoryExplorer.Explore(story).Mistakes;

        Assert.Equal(2, mistakes.Count);
        Assert.All(mistakes, mistake => Assert.Contains("never ends", mistake));
        Assert.Contains(mistakes, mistake => mistake.StartsWith("night: parts.moon:", StringComparison.Ordinal) && mistake.Contains("after choosing \""));
    }

    [Fact]
    public void AnEndingAndAChoiceAndAPartThatNobodyCanReachAreFound()
    {
        // Only the second scene sets the fact, which is too late for the choice in the first one.
        Story story = Create(
            ("first", Scene(
                [To("bad", needs: "never"), To("good")],
                ("hello", Ask(Line("smith", "Well?", Arrive), Answer("Open", "end"), Answer("Closed", "secret", needs: "late"))),
                ("secret", Say("end", Line("smith", "Nobody hears this."))))),
            ("good", LastScene("good", ("late", Say("end", Line("smith", "Done.", Arrive)) with { Sets = ["late"] }))),
            ("bad", LastScene("bad", ("lost", Say("end", Line("smith", "Lost.", Arrive)) with { Sets = ["never"] }))));

        StoryReport report = StoryExplorer.Explore(story);

        Assert.Equal(["good"], report.Endings);
        Assert.Equal(
            [
                "first: parts.hello.choices[1]: This choice is never open, whatever happened before.",
                "first: parts.secret: No way leads here, so nobody ever reads it.",
                "bad: parts.lost: No way leads here, so nobody ever reads it.",
                "bad: The ending 'bad' cannot be reached.",
            ],
            report.Mistakes);
    }

    [Fact]
    public void WhoSpeaksWithoutBeingThereIsFoundWithTheWayToTheMistake()
    {
        Story story = Create(("scene", LastScene(
            "end",
            ("hello", Ask(Line("smith", "Stay?", Arrive), Answer("Stay", "talk"), Answer("Go", "leave"))),
            ("leave", Say("talk", Line("heroine", "Bye.", new StageDirection { Leave = "smith" }))),
            ("talk", Say("end", Line("smith", "Good."))))));

        string mistake = Assert.Single(StoryExplorer.Explore(story).Mistakes);

        Assert.StartsWith("scene: parts.talk.lines[0]: 'smith' speaks, but is not there.", mistake);
        Assert.EndsWith("after choosing \"Go\".", mistake);
    }

    public static TheoryData<string, string> WrongDirections => new()
    {
        { "enterTwice", "'smith' comes in, but is there already." },
        { "sameSpot", "'well digger' comes in where 'heroine' stands." },
        { "leaveWithoutBeingThere", "A direction is about 'well digger', who is not there." },
        { "lookAtNobody", "A direction is about 'well digger', who is not there." },
    };

    [Theory]
    [MemberData(nameof(WrongDirections))]
    public void DirectionsThatCannotHappenAreFound(string kind, string expected)
    {
        StageDirection wrong = kind switch
        {
            "enterTwice" => new StageDirection { Enter = "smith" },
            "sameSpot" => new StageDirection { Enter = "well digger", At = StageSpot.Left },
            "leaveWithoutBeingThere" => new StageDirection { Leave = "well digger" },
            _ => new StageDirection { Who = "smith", LookAt = "well digger" },
        };
        Story story = Create(("scene", LastScene("end", ("hello", Say("end", Line("smith", "Hm.", [.. Arrive, wrong]))))));

        Assert.Contains(expected, Assert.Single(StoryExplorer.Explore(story).Mistakes));
    }

    /// <summary>The engine knows nothing of locks, but the direction of the test says what is wrong with them.</summary>
    [Fact]
    public void ADirectionOfTheGameSaysItselfWhenItCannotHappen()
    {
        StageDirection enter = new() { Enter = "well digger" };
        LockDirection @lock = new() { Lock = "well digger" };
        LockDirection unlock = new() { Unlock = "well digger" };

        Assert.Empty(StoryExplorer.Explore(CreateStoryWithDirections([enter, @lock, unlock])).Mistakes);
        Assert.Contains("is locked already", Assert.Single(StoryExplorer.Explore(CreateStoryWithDirections([enter, @lock, @lock])).Mistakes));
        Assert.Contains("is not locked", Assert.Single(StoryExplorer.Explore(CreateStoryWithDirections([enter, unlock])).Mistakes));
        Assert.Contains("who is not there", StoryExplorer.Explore(CreateStoryWithDirections([@lock])).Mistakes[0]);
    }

    /// <summary>In a line that is read with different people around, those who are not there feel nothing.</summary>
    [Fact]
    public void AFeelingIsWrongOnlyWhenItsPersonIsNeverThere()
    {
        Story sometimes = CreateStoryWithFeeling("smith");
        Story never = CreateStoryWithFeeling("baker");

        Assert.Empty(StoryExplorer.Explore(sometimes).Mistakes);
        Assert.StartsWith(
            "scene: parts.talk.lines[0]: 'baker' feels something, but is never there.", Assert.Single(StoryExplorer.Explore(never).Mistakes));
    }

    [Fact]
    public void ASceneWithoutAPlaceIsFound()
    {
        Story story = Create(("scene", LastScene("end", ("hello", Say("end", Line(null, "Dark."))))));

        Assert.Contains("There is no place yet", Assert.Single(StoryExplorer.Explore(story).Mistakes));
    }

    /// <summary>The next story can only ask for what the last one left behind, so this is tried from the end of each story on.</summary>
    [Fact]
    public void AJarFromAnEarlierStoryOpensAPartOfTheNextOne()
    {
        ConversationWay found = new() { Needs = ["found-jar-hello"], GoTo = "jar" };
        SceneFile scene = LastScene(
            "end",
            ("hello", Ask(Line("smith", "Well?", Arrive), Answer("Speak", "speak"), Answer("Leave", "end"))),
            ("speak", Say("end", Line("heroine", "Hello.")) with { Sets = ["my-jar-hello"] }),
            ("jar", Say("end", Line("smith", "A jar!", Arrive))));
        StorySettings settings = new()
        {
            Cast = Cast,
            Places = ["well"],
            FindFactForNextStory = fact => fact.StartsWith("my-", StringComparison.Ordinal) ? "found-" + fact["my-".Length..] : null,
        };
        Story story = Create(settings, ("scene", scene with { Beginnings = [found, .. scene.Beginnings] }));
        Story silent = Create(settings, ("scene", scene with { Beginnings = [found with { Needs = ["found-jar-other"] }, .. scene.Beginnings] }));

        Assert.Empty(StoryExplorer.Explore(story).Mistakes);
        Assert.Contains("parts.jar: No way leads here", Assert.Single(StoryExplorer.Explore(silent).Mistakes));
    }

    /// <summary>A story of a game seen from above can happen wherever its people stand, so nobody has to name a place.</summary>
    [Fact]
    public void AStoryWithoutPlacesNeedsNone()
    {
        StorySettings settings = new() { Cast = Cast };
        Story story = Create(settings, ("scene", LastScene("end", ("hello", Say("end", Line(null, "Dark."))))));

        Assert.Empty(StoryExplorer.Explore(story).Mistakes);
    }

    [Fact]
    public void AStoryCanBeTriedWithFactsOfTheGame()
    {
        ConversationWay rich = new() { Needs = ["has-gold"], GoTo = "gold" };
        SceneFile scene = LastScene("end", ("hello", Say("end", Line("smith", "Hm.", Arrive))), ("gold", Say("end", Line("smith", "Gold!", Arrive))));
        StorySettings settings = new() { Cast = Cast, StartingFacts = ["has-gold"] };
        Story story = Create(settings, ("scene", scene with { Beginnings = [rich, .. scene.Beginnings] }));

        Assert.Contains("parts.gold", Assert.Single(StoryExplorer.Explore(story).Mistakes));
        Assert.Empty(StoryExplorer.Explore(story, startingFacts: [["has-gold"]]).Mistakes);
    }

    [Fact]
    public void ARuleOpensAnEndingThatNoSceneOpensByItself()
    {
        StoryRule both = new("both", ["one", "two"], facts => facts.Contains("one") && facts.Contains("two"));
        Story story = Create(
            [both],
            ("first", Scene(
                [To("second")],
                ("hello", Ask(Line("smith", "One?", Arrive), Answer("Yes", "yes"), Answer("No", "end"))),
                ("yes", Say("end", Line("smith", "One.")) with { Sets = ["one"] }))),
            ("second", Scene(
                [To("good", needs: "both"), To("plain")],
                ("hello", Ask(Line("smith", "Two?", Arrive), Answer("Yes", "yes"), Answer("No", "end"))),
                ("yes", Say("end", Line("smith", "Two.")) with { Sets = ["two"] }))),
            ("good", LastScene("good", ("end-of-it", Say("end", Line("smith", "Both.", Arrive))))),
            ("plain", LastScene("plain", ("end-of-it", Say("end", Line("smith", "Not both.", Arrive))))));

        StoryReport report = StoryExplorer.Explore(story);

        Assert.Empty(report.Mistakes);
        Assert.Equal(["good", "plain"], report.Endings.Order());
    }

    /// <summary>
    /// A hundred choices have more ways than anybody could count. Each fact is asked for only shortly after it was set, so there are only few
    /// different situations.
    /// </summary>
    [Fact]
    public void AStoryOfEightThousandWordsIsTriedInASecondOrTwo()
    {
        const int SceneCount = 100;
        string words = string.Join(' ', Enumerable.Repeat("word", 16)) + ".";
        (string, SceneFile)[] scenes = [.. Enumerable.Range(0, SceneCount).Select(number => ($"scene-{number}", CreateLongScene(number, SceneCount, words)))];
        Story story = Create(scenes);
        int wordCount = scenes.Sum(scene => scene.Item2.Parts.Values.Sum(part => part.Lines.Sum(line => line.Says.Split(' ').Length)));
        Assert.True(wordCount >= 8000, $"The story has only {wordCount} words.");

        Stopwatch watch = Stopwatch.StartNew();
        StoryReport report = StoryExplorer.Explore(story);

        Assert.Empty(report.Mistakes);
        Assert.True(report.SituationCount < 20 * SceneCount, $"There were {report.SituationCount} situations.");
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"It took {watch.Elapsed}.");
    }

    private static Story CreateStoryWithDirections(StageDirection[] directions)
    {
        return Create(("scene", LastScene("end", ("hello", Say("end", Line("smith", "Hm.", [.. Arrive, .. directions]))))));
    }

    private static Story CreateStoryWithFeeling(string person)
    {
        return Create(("scene", LastScene(
            "end",
            ("hello", Ask(Line("smith", "Stay?", Arrive), Answer("Stay", "talk"), Answer("Go", "leave"))),
            ("leave", Say("talk", Line("heroine", "Bye.", new StageDirection { Leave = "smith" }))),
            ("talk", Say("end", Line("heroine", "Good.", new StageDirection { Who = person, Feels = "sad" }))))));
    }

    private static SceneFile CreateLongScene(int number, int count, string words)
    {
        (string, ScenePart)[] parts =
        [
            ("begin", Say("ask", Line("smith", words, Arrive), Line("heroine", words))),
            ("ask", Ask(
                Line("smith", words),
                number == 0 ? Answer("Plain", "no") : Answer("Remember", "no", needs: $"yes-{number - 1}"),
                Answer("Yes", "yes"),
                Answer("No", "no"))),
            ("yes", Say("end", Line("heroine", words)) with { Sets = [$"yes-{number}"] }),
            ("no", Say("end", Line("heroine", words))),
        ];
        return number == count - 1 ? LastScene("end", parts) : Scene([To($"scene-{number + 1}")], parts);
    }
}
