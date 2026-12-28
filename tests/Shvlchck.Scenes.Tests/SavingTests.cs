// 261228_code
// 261228_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Conversations;
using Shvlchck.Core;
using static Shvlchck.Scenes.Tests.TestStories;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests what a player keeps: saved stories, lines that were read, and chapters that were reached.</summary>
public sealed class SavingTests
{
    [Fact]
    public void ABookWithoutAStoryHasNone()
    {
        StoryBook book = new(PlayerFiles.InMemory());

        Assert.Equal((3, false), (book.Count, book.HasStory));
        Assert.Null(book.Newest);
        Assert.Null(book.Load(0));
    }

    [Fact]
    public void ABookHoldsAsManyStoriesAsTheGameWants()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        StoryBook book = new(files, count: 2);
        StoryPosition first = new([new StoryVisit("first", "hello", Answer: 1), new StoryVisit("first", "bad")], Line: 2) { StartingFacts = ["has-gold"] };
        book.Save(0, first, "Morning");
        book.Save(1, new StoryPosition([new StoryVisit("first", "hello")], Line: 0), "Evening");

        StoryBook again = new(files, count: 2);

        Assert.Equal((1, null), (again.Newest, again.FirstEmpty));
        Assert.Equal("Morning", again.GetTitle(0));
        StoryPosition loaded = again.Load(0)!;
        Assert.Equal(first.Visits, loaded.Visits);
        Assert.Equal(first.StartingFacts, loaded.StartingFacts);
        Assert.Equal(2, loaded.Line);
    }

    [Fact]
    public void ReadLinesAreKnownAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        ReadLines lines = new(new SafePlayerFiles(files));
        lines.Remember("first", new ConversationPlace("hello", 0));
        lines.Save();

        ReadLines again = new(new SafePlayerFiles(files));

        Assert.True(again.WasRead("first", new ConversationPlace("hello", 0)));
        Assert.False(again.WasRead("first", new ConversationPlace("hello", 1)));
        Assert.False(again.WasRead("second", new ConversationPlace("hello", 0)));
    }

    /// <summary>A game offers every chapter that was reached, so one without a way would begin nothing.</summary>
    [Theory]
    [InlineData("[]", PlayerFileProblem.None)]
    [InlineData("[null]", PlayerFileProblem.Unreadable)]
    public void ADamagedChapterWithoutAWayWasNotReached(string visits, PlayerFileProblem problem)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(
            folder.PathTo("chapters.json"), $$"""{ "formatVersion": 1, "ways": { "night": { "visits": {{visits}}, "foundFacts": [] } } }""");
        SafePlayerFiles files = new(PlayerFiles.InFolder(folder.FullPath), TextWriter.Null);

        Chapters chapters = new(files);

        Assert.Equal(problem, files.Problem);
        Assert.False(chapters.HasReached("night"));
        Assert.Null(chapters.Find("night"));
    }

    [Fact]
    public void AChapterRemembersTheWayThatLedToIt()
    {
        Story story = Create(
            ("day", Scene([To("night")], ("sun", Ask(Line("smith", "Work?", Arrive), Answer("Yes", "yes"), Answer("No", "end"))),
                ("yes", Say("end", Line("smith", "Good.")) with { Sets = ["worked"] }))),
            ("night", LastScene("end", ("moon", Say("end", Line(null, "Sleep.", new StageDirection { ChangePlace = "well" }))))));
        PlayerFiles files = PlayerFiles.InMemory();
        Chapters chapters = new(new SafePlayerFiles(files));
        StoryProgress progress = StoryProgress.Begin(story);
        progress.Conversation.Choose(0);
        progress.Follow();
        chapters.Remember(progress.Position, ["night"]);
        Assert.False(chapters.HasReached("night"));

        progress.Conversation.GoOn();
        progress.Follow();
        chapters.Remember(progress.Position, ["night"]);

        Chapters again = new(new SafePlayerFiles(files));
        Assert.True(again.HasReached("night"));
        Assert.Null(again.Find("day"));
        StoryProgress continued = StoryProgress.Continue(story, again.Find("night")!);
        Assert.Equal("Sleep.", continued.Line?.Says);
        Assert.Contains("worked", continued.Facts);
    }
}
