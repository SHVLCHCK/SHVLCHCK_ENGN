// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using static Shvlchck.Scenes.Tests.TestStories;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests that a story is the same after saving, loading and going back, whatever way led there.</summary>
public sealed class StoryProgressTests
{
    [Fact]
    public void EverythingSaidSoFarHasTheChosenAnswersInIt()
    {
        StoryProgress story = StoryProgress.Begin(CreateTwoScenes("How are you?"));
        Assert.Equal(["Hello."], story.ListSaid().Select(said => said.Text));

        ReadToTheEnd(story, [1]);

        Assert.Equal(["Hello.", "How are you?", "Bad", "Oh.", "Night."], story.ListSaid().Select(said => said.Text));
        Assert.Null(story.ListSaid()[2].Line);
        Assert.Equal("shaft", story.ListSaid()[^1].Place);
    }

    [Fact]
    public void ANewSceneBeginsWithAnEmptyStage()
    {
        StoryProgress story = ReadToTheEnd(StoryProgress.Begin(CreateTwoScenes("How are you?")), [0]);

        Assert.Equal("shaft", story.Stage.Place);
        Assert.Empty(story.Stage.People);
    }

    [Fact]
    public void LooksLastOnlyForOneLine()
    {
        Story story = Create(("scene", LastScene("end", ("hello", Say(
            "end",
            Line("smith", "Hm.", [.. Arrive, new StageDirection { Who = "smith", LookAt = "heroine" }]),
            Line("smith", "Well."))))));
        StoryProgress progress = StoryProgress.Begin(story);
        Assert.Equal("heroine", progress.Stage.FindLook("smith"));

        GoOn(progress, []);

        Assert.Null(progress.Stage.FindLook("smith"));
    }

    [Fact]
    public void AnOlderPositionInAPartThatBecameShorterContinuesAtItsLastLine()
    {
        StoryPosition old = new([new StoryVisit("first", "hello")], Line: 7);

        StoryProgress story = StoryProgress.Continue(CreateTwoScenes("How are you?"), old);

        Assert.Equal("How are you?", story.Line?.Says);
    }

    [Fact]
    public void AnOlderPositionInAPartThatIsGoneContinuesAtTheLastPartThatStillExists()
    {
        StoryPosition old = new(
            [new StoryVisit("first", "hello", Answer: 1), new StoryVisit("first", "removed"), new StoryVisit("removed", "also")], Line: 1);

        StoryProgress story = StoryProgress.Continue(CreateTwoScenes("How are you?"), old);

        Assert.Equal("How are you?", story.Line?.Says);
        Assert.Equal(2, story.Conversation.Choices.Count);
    }

    [Fact]
    public void AnOlderPositionWithAnAnswerThatIsGoneStillContinues()
    {
        StoryPosition old = new([new StoryVisit("first", "hello", Answer: 5), new StoryVisit("first", "bad")], Line: 0);

        StoryProgress story = StoryProgress.Continue(CreateTwoScenes("How are you?"), old);

        Assert.Equal("Oh.", story.Line?.Says);
        Assert.Equal(["Hello.", "How are you?", "Oh."], story.ListSaid().Select(said => said.Text));
        Assert.Equal("How are you?", story.GoBack().Line?.Says);
    }

    [Fact]
    public void AnOlderPositionOfWhichNothingIsLeftBeginsAnew()
    {
        StoryPosition old = new([new StoryVisit("removed", "part")], Line: 3);

        Assert.Equal("Hello.", StoryProgress.Continue(CreateTwoScenes("How are you?"), old).Line?.Says);
    }

    [Fact]
    public void ARuleSetsItsFactAtOnceAndAlsoAfterLoading()
    {
        StoryRule[] rules =
        [
            new("second", ["first"], facts => facts.Contains("first")),
            new("first", ["heard"], facts => facts.Contains("heard")),
        ];
        Story story = Create(rules, ("scene", LastScene("end", ("hello", Say("end", Line("smith", "Hm.", Arrive)) with { Sets = ["heard"] }))));
        StoryProgress progress = StoryProgress.Begin(story);

        Assert.Equal(["first", "heard", "second"], progress.Facts.Order());
        Assert.Equal(progress.Facts.Order(), StoryProgress.Continue(story, progress.Position).Facts.Order());
    }

    /// <summary>What a rule says is also true for facts that a game or the story before brings along.</summary>
    [Fact]
    public void RulesFollowFromTheFactsAtTheBeginningToo()
    {
        StoryRule[] rules =
        [
            new("rich", ["wealthy"], facts => facts.Contains("wealthy")),
            new("wealthy", ["has-gold"], facts => facts.Contains("has-gold")),
        ];
        ConversationWay rich = new() { Needs = ["rich"], GoTo = "gold" };
        SceneFile scene = LastScene("poor", ("hello", Say("end", Line("smith", "Hm.", Arrive))), ("gold", Say("end", Line("smith", "Gold!", Arrive))));
        Story story = Create(rules, ("scene", scene with { Beginnings = [rich, .. scene.Beginnings] }));
        string[] startingFacts = ["has-gold"];

        StoryProgress progress = StoryProgress.Begin(story, startingFacts);

        Assert.Equal("Gold!", progress.Line?.Says);
        Assert.Equal(["has-gold", "rich", "wealthy"], progress.Facts.Order());
        Assert.Equal(startingFacts, progress.Position.StartingFacts);
        Assert.Equal(progress.Facts.Order(), StoryProgress.Continue(story, progress.Position).Facts.Order());

        // Both checks play the same way, so they agree with the game.
        Assert.Empty(StoryExplorer.Explore(story, [startingFacts]).Mistakes);
        StoryWay way = Assert.Single(StoryWays.ReadAll(story, new StoryWaysSettings { StartingFacts = startingFacts }));
        Assert.Equal(progress.Facts.Order(), way.Facts.Order());
    }

    /// <summary>The numbers of a saved story can be wrong, or from before the line changed.</summary>
    [Theory]
    [InlineData(0, -5, 0)]
    [InlineData(0, 99, 3)]
    [InlineData(1, 0, 0)]
    [InlineData(7, 2, null)]
    public void DirectionsThatAreLeftBelongToTheirLine(int line, int done, int? expected)
    {
        StoryPosition saved = new([new StoryVisit("first", "hello")], line) { DirectionsDone = done };

        StoryProgress story = StoryProgress.Continue(CreateTwoScenes("How are you?"), saved);

        Assert.Equal(expected, story.Position.DirectionsDone);
    }

    [Fact]
    public void AStoryCanBeginWithFactsThatAreAlreadyThere()
    {
        ConversationWay rich = new() { Needs = ["has-gold"], GoTo = "gold" };
        SceneFile scene = LastScene("end", ("hello", Say("end", Line("smith", "Hm."))), ("gold", Say("end", Line("smith", "Gold!"), Line("smith", "Mine?"))));
        Story story = Create(("scene", scene with { Beginnings = [rich, .. scene.Beginnings] }));

        StoryProgress progress = StoryProgress.Begin(story, ["has-gold"]);

        Assert.Equal("Hm.", StoryProgress.Begin(story).Line?.Says);
        Assert.Equal("Gold!", progress.Line?.Says);
        GoOn(progress, []);
        Assert.Equal(["has-gold"], StoryProgress.Continue(story, progress.Position).Facts);
    }

    /// <summary>Its mark goes when its person goes, like everything else about them.</summary>
    [Fact]
    public void ADirectionOfTheGameChangesTheStageForGood()
    {
        Story story = Create(("scene", LastScene("end", ("hello", Say(
            "end",
            Line("smith", "Hm.", [.. Arrive, new LockDirection { Lock = "smith" }]),
            Line("smith", "Well."),
            Line(null, "He goes and comes.", new StageDirection { Leave = "smith" }, new StageDirection { Enter = "smith" }))))));
        StoryProgress progress = StoryProgress.Begin(story);
        GoOn(progress, []);

        Assert.True(LockDirection.IsLocked(progress.Stage, "smith"));
        Assert.True(LockDirection.IsLocked(StoryProgress.Continue(story, progress.Position).Stage, "smith"));
        GoOn(progress, []);
        Assert.False(LockDirection.IsLocked(progress.Stage, "smith"));
    }

    private static Story CreateTwoScenes(string question)
    {
        return Create(
            ("first", Scene(
                [To("second")],
                ("hello", new ScenePart
                {
                    Lines = [Line("smith", "Hello.", Arrive), Line("smith", question)],
                    Choices = [Answer("Good", "good"), Answer("Bad", "bad")],
                }),
                ("good", Say("end", Line("smith", "Ah."))),
                ("bad", Say("end", Line("smith", "Oh."))))),
            ("second", LastScene("end", ("night", Say("end", Line(null, "Night.", new StageDirection { ChangePlace = "shaft" }))))));
    }

    private static int CountAnswers(StoryProgress story)
    {
        return story.Position.Visits.Count(visit => visit.Answer is not null);
    }

    private static StoryProgress ReadToTheEnd(StoryProgress story, int[] answers)
    {
        while (story.Ending is null)
        {
            GoOn(story, answers);
        }

        return story;
    }

    /// <summary>Goes on by one line. The answers are taken by turns, from the beginning of the story.</summary>
    private static bool GoOn(StoryProgress story, int[] answers)
    {
        if (story.Conversation.Choices.Count > 0)
        {
            int answer = answers[CountAnswers(story) % answers.Length];
            story.Conversation.Choose(Math.Min(answer, story.Conversation.Choices.Count - 1));
        }
        else
        {
            story.Conversation.GoOn();
        }

        return story.Follow();
    }
}
