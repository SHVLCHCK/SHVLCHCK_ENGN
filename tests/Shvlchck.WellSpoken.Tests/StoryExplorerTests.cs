// 261228_code
// 261228_documentation
using System.Diagnostics;
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;
using static Shvlchck.WellSpoken.Tests.TestStories;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests the reader that tries every way through a story, first with the real one and then with stories that have mistakes.</summary>
public sealed class StoryExplorerTests
{
    /// <summary>A text says which way leads to a mistake, so this fails with everything a writer needs.</summary>
    [Fact]
    public void EveryWayThroughTheRealStoryEndsAndEverythingInItCanBeRead()
    {
        StoryReport report = StoryExplorer.Explore(TestFiles.Game.Story);

        Assert.True(report.Mistakes.Count == 0, string.Join(Environment.NewLine, report.Mistakes));
        Assert.Equal(["a-good-secret", "deep-water", "honey-for-water"], report.Endings.Order(StringComparer.Ordinal));
    }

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

    [Fact]
    public void AJarIsOpenedOnceAndClosedOnlyWhenItIsOpen()
    {
        StageDirection enter = new() { Enter = "well digger" };
        StageDirection open = new() { Open = "well digger" };
        StageDirection seal = new() { Seal = "well digger" };

        Assert.Empty(StoryExplorer.Explore(CreateStoryWithDirections([enter, open, seal])).Mistakes);
        Assert.Contains("is open already", Assert.Single(StoryExplorer.Explore(CreateStoryWithDirections([enter, open, open])).Mistakes));
        Assert.Contains("was not open", Assert.Single(StoryExplorer.Explore(CreateStoryWithDirections([enter, seal])).Mistakes));
        Assert.Contains("who is not there", StoryExplorer.Explore(CreateStoryWithDirections([open])).Mistakes[0]);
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
        Story story = Create(("scene", scene with { Beginnings = [found, .. scene.Beginnings] }));
        Story silent = Create(("scene", scene with { Beginnings = [found with { Needs = ["found-jar-other"] }, .. scene.Beginnings] }));

        Assert.Empty(StoryExplorer.Explore(story).Mistakes);
        Assert.Contains("parts.jar: No way leads here", Assert.Single(StoryExplorer.Explore(silent).Mistakes));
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
