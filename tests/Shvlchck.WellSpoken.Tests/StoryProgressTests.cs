// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests that the real story is the same after saving, loading and going back, whatever way led there.</summary>
public sealed class StoryProgressTests
{
    private static readonly Story RealStory = TestFiles.Game.Story;

    /// <summary>What the player answers by turns at the choices of the real story. Where a choice has fewer answers, it is the last one.</summary>
    public static TheoryData<int, int> Ways => new() { { 0, 0 }, { 0, 1 }, { 1, 0 }, { 2, 2 } };

    /// <summary>A text says which way leads to a mistake, so this fails with everything a writer needs.</summary>
    [Fact]
    public void EveryWayThroughTheStoryEndsAndEverythingInItCanBeRead()
    {
        StoryReport report = StoryExplorer.Explore(RealStory);

        Assert.True(report.Mistakes.Count == 0, string.Join(Environment.NewLine, report.Mistakes));
        Assert.Equal(["a-good-secret", "deep-water", "honey-for-water"], report.Endings.Order(StringComparer.Ordinal));
    }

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
    public void AStoryBeginsWithTheJarOfTheOneBefore()
    {
        StoryProgress first = ReadToTheEnd(StoryProgress.Begin(RealStory), [1]);
        Assert.Equal("at-the-well", first.Position.Visits[0].Part);
        IReadOnlyList<string> found = RealStory.FindFactsForNextStory(first.Facts);
        Assert.Equal(["found-jar-price", "found-jar-slowly", "found-jar-water"], found);

        StoryProgress second = ReadToTheEnd(StoryProgress.Begin(RealStory, found), [0]);

        // It is the same voice and the same words that she spoke into it.
        string[] spoken = [.. first.ListSaid().Where(said => said.Line?.Voice == "heroine in a jar").Select(said => said.Text)];
        string[] heard = [.. second.ListSaid().Where(said => said.Line?.Who == "heroine in a jar").Select(said => said.Text)];
        Assert.Equal(3, spoken.Length);
        Assert.Equal(spoken, heard);
        Assert.Equal(["found-jar-badgers", "found-jar-boots", "found-jar-together"], RealStory.FindFactsForNextStory(second.Facts));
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
            Assert.Equal(found, continued.Position.StartingFacts);
            GoOn(story, [0]);
        }

        Assert.Equal(found, story.GoBack().Position.StartingFacts);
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
                $"{story.Scene.Name} {story.Conversation.Place} {story.Ending}",
                $"{story.StageBefore.Describe()} -> {story.Stage.Describe()}",
                string.Join(' ', story.Facts.Order()),
                string.Join('|', story.Conversation.Choices.Select(choice => choice.Text)),
                .. story.ListSaid().Select(said => $"{said.Line?.Who}: {said.Text} ({said.Place})"),
            ]);
    }
}
