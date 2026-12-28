// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Saving;
using Shvlchck.Games.WellSpoken.Telling;
using static Shvlchck.WellSpoken.Tests.TestStories;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests that a story is the same after saving, loading and going back, whatever way led there.</summary>
public sealed class StoryProgressTests
{
    private static readonly Story RealStory = TestFiles.Game.Story;

    /// <summary>What the player answers by turns at the choices of the real story. Where a choice has fewer answers, it is the last one.</summary>
    public static TheoryData<int, int> Ways => new() { { 0, 0 }, { 0, 1 }, { 1, 0 }, { 2, 2 } };

    [Theory]
    [MemberData(nameof(Ways))]
    public void SavingAndContinuingAtEveryLineLeadsToTheSameEnd(int first, int second)
    {
        int[] answers = [first, second];
        StoryProgress story = StoryProgress.Begin(RealStory);
        string end = Describe(ReadToTheEnd(StoryProgress.Begin(RealStory), answers));
        int lines = 0;

        do
        {
            StoryProgress continued = StoryProgress.Continue(RealStory, SaveAndLoad(story.Position));
            Assert.Equal(Describe(story), Describe(continued));
            Assert.Equal(end, Describe(ReadToTheEnd(continued, answers)));
            lines++;
        }
        while (GoOn(story, answers) && story.Ending is null);

        Assert.True(lines > 250);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void GoingBackAtEveryLineAndAnsweringTheSameLeadsToTheSameEnd(int first, int second)
    {
        int[] answers = [first, second];
        string end = Describe(ReadToTheEnd(StoryProgress.Begin(RealStory), answers));
        StoryProgress story = StoryProgress.Begin(RealStory);

        while (story.Ending is null)
        {
            int answered = CountAnswers(story);
            Assert.Equal(answered > 0, story.CanGoBack);

            if (story.CanGoBack)
            {
                StoryProgress back = story.GoBack();
                Assert.Equal(answered - 1, CountAnswers(back));
                Assert.NotEmpty(back.Conversation.Choices);
                Assert.Equal(end, Describe(ReadToTheEnd(back, answers)));
            }

            GoOn(story, answers);
        }

        Assert.NotEmpty(story.GoBack().Conversation.Choices);
    }

    [Fact]
    public void GoingBackForgetsWhatHappenedAfterTheChoice()
    {
        StoryProgress story = ReadToTheEnd(StoryProgress.Begin(RealStory), [0]);
        Assert.Contains("my-jar-together", story.Facts);

        StoryProgress back = story.GoBack();

        Assert.Null(back.Ending);
        Assert.Contains("my-jar-boots", back.Facts);
        Assert.DoesNotContain("my-jar-together", back.Facts);
        Assert.Contains("my-jar-slowly", ReadToTheEnd(back, [1]).Facts);

        while (story.CanGoBack)
        {
            story = story.GoBack();
        }

        Assert.Equal("at-the-well", story.Conversation.Place?.Part);
    }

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

    [Fact]
    public void ABookWithoutAStoryHasNone()
    {
        StoryBook book = new(PlayerFiles.InMemory());

        Assert.False(book.HasStory);
        Assert.Null(book.Newest);
        Assert.Null(book.Load(0));
    }

    [Fact]
    public void AStoryBeginsWithTheJarOfTheOneBefore()
    {
        StoryProgress first = ReadToTheEnd(StoryProgress.Begin(RealStory), [1]);
        Assert.Equal("at-the-well", first.Position.Visits[0].Part);
        IReadOnlyList<string> found = JarForLater.GetFoundFacts(first.Facts);
        Assert.Equal(["found-jar-price", "found-jar-slowly", "found-jar-water"], found);

        StoryProgress second = ReadToTheEnd(StoryProgress.Begin(RealStory, found), [0]);

        // It is the same voice and the same words that she spoke into it.
        string[] spoken = [.. first.ListSaid().Where(said => said.Line?.Voice == "heroine in a jar").Select(said => said.Text)];
        string[] heard = [.. second.ListSaid().Where(said => said.Line?.Who == "heroine in a jar").Select(said => said.Text)];
        Assert.Equal(3, spoken.Length);
        Assert.Equal(spoken, heard);
        Assert.Equal(["found-jar-badgers", "found-jar-boots", "found-jar-together"], JarForLater.GetFoundFacts(second.Facts));
    }

    [Fact]
    public void TheJarOfTheStoryBeforeStaysWithASavedStory()
    {
        string[] found = ["found-jar-badgers", "found-jar-sit", "found-jar-worth"];
        StoryProgress story = StoryProgress.Begin(RealStory, found);

        for (int line = 0; line < 60; line++)
        {
            StoryProgress continued = StoryProgress.Continue(RealStory, SaveAndLoad(story.Position));
            Assert.Equal(Describe(story), Describe(continued));
            Assert.Equal(found, continued.Position.FoundFacts);
            GoOn(story, [0]);
        }

        Assert.Equal(found, story.GoBack().Position.FoundFacts);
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

    private static StoryPosition SaveAndLoad(StoryPosition position)
    {
        PlayerFiles files = PlayerFiles.InMemory();
        new StoryBook(files).Save(0, position, "Test");
        return new StoryBook(files).Load(0)!;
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

    /// <summary>Everything that a player could notice.</summary>
    private static string Describe(StoryProgress story)
    {
        return string.Join(
            '\n',
            [
                $"{story.Scene.FileName} {story.Conversation.Place} {story.Ending}",
                $"{story.StageBefore.Describe()} -> {story.Stage.Describe()}",
                string.Join(' ', story.Facts.Order()),
                string.Join('|', story.Conversation.Choices.Select(choice => choice.Text)),
                .. story.ListSaid().Select(said => $"{said.Line?.Who}: {said.Text} ({said.Place})"),
            ]);
    }
}
