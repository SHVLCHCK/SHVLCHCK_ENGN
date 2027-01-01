// 270101_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Menus;
using static Shvlchck.Scenes.Tests.TestStories;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests how a story is told in its time, with and without a voice, and with a task that a game adds.</summary>
public sealed class SceneReaderTests
{
    private const int StepsPerSecond = 60;
    private static readonly SceneInput Nothing = default;
    private static readonly SceneInput Press = new(new ConversationInput(IsGoOnPressed: true));

    private static readonly Story Bucket = Create(
        ("day", Scene(
            [To("night")],
            ("hello", new ScenePart
            {
                Lines =
                [
                    Line("smith", "Hello.", [.. Arrive, new StageDirection { Wait = 1f }, new StageDirection { PlaySound = "knock" }]),
                    Line("heroine", "Is that my bucket?"),
                ],
                Choices = [Answer("Take it", "take"), Answer("Leave it", "end")],
            }),
            ("take", Say("end", Line("heroine", "It is heavy.", new LockDirection { Lock = "smith" }, new StageDirection { Leave = "smith" }))))),
        ("night", LastScene("night", ("moon", Say("end", Line(null, "It is late.", new StageDirection { ChangePlace = "shaft" }))))));

    /// <summary>A game needs neither voices nor sounds nor saved lines to tell a story.</summary>
    [Fact]
    public void AStoryWithoutAnythingElseCanBeReadToItsEnd()
    {
        SceneReader reader = Begin(new SceneReaderSettings
        {
            Box = Box, Font = Font, StepsPerSecond = StepsPerSecond, SelfReading = new SelfReadingSettings { SecondsAfterLine = 1f, SecondsPerSilentLetter = 0.05f },
        });
        Assert.False(reader.IsBoxVisible);
        Assert.Null(reader.Speaker);

        Step(reader, Nothing, 70);
        Assert.True(reader.IsBoxVisible);
        Assert.Equal("smith", reader.Speaker);
        Assert.False(reader.CanSkip);

        for (int press = 0; press < 40 && reader.Progress.Ending is null; press++)
        {
            Step(reader, Press, 1);
            Step(reader, Nothing, 20);
        }

        Assert.Equal("night", reader.Progress.Ending);
        Assert.False(reader.IsBoxVisible);
        reader.Step(Press);
    }

    [Fact]
    public void WordsAppearWithTheVoiceAndTheButtonStopsIt()
    {
        TestSpeaker speaker = new();
        SceneReader reader = Begin(CreateSettings() with { Speaker = speaker });
        Assert.Empty(speaker.Said);
        reader.Step(Press);
        Assert.Equal(["well: Hello."], speaker.Said);

        speaker.CharactersBegun = 3;
        Step(reader, Nothing, 60);
        Assert.InRange(reader.Box.Text.LettersShown, 1, 6);
        reader.Step(Press);

        Assert.True(reader.Box.Text.IsComplete);
        Assert.False(speaker.IsSpeaking);
        Assert.Equal("Hello.", reader.Progress.Line?.Says);
    }

    [Fact]
    public void ReadingBySelfWaitsForTheVoiceAndStopsAtAChoice()
    {
        TestSpeaker speaker = new();
        SceneReader reader = Begin(CreateSettings() with { Speaker = speaker });
        reader.Step(Press with { Command = SceneCommand.ReadBySelf });
        speaker.CharactersBegun = 100;
        Step(reader, Nothing, 600);
        Assert.Equal("Hello.", reader.Progress.Line?.Says);

        speaker.Stop();
        Step(reader, Nothing, 120);
        Assert.Equal("Is that my bucket?", reader.Progress.Line?.Says);

        speaker.CharactersBegun = 100;
        speaker.Stop();
        Step(reader, Nothing, 600);
        Assert.NotEmpty(reader.Box.Choices);
    }

    [Fact]
    public void OnlyReadLinesAreSkippedAndWithoutSounds()
    {
        TestDirections directions = new();
        SceneReaderSettings settings = CreateSettings() with
        {
            Directions = directions, ReadLines = new ReadLines(new SafePlayerFiles(PlayerFiles.InMemory())),
        };
        SceneReader first = Begin(settings);
        Assert.False(first.CanSkip);
        ReadUntilChoice(first);
        Assert.Equal(1, directions.Handled.Count(direction => direction.PlaySound == "knock"));
        directions.Handled.Clear();

        SceneReader second = Begin(settings);
        Assert.True(second.CanSkip);
        second.Step(new SceneInput(default, SceneCommand.Skip));
        Step(second, Nothing, 60);

        Assert.NotEmpty(second.Box.Choices);
        Assert.False(second.IsSkipping);
        Assert.DoesNotContain(directions.Handled, direction => direction.PlaySound is not null);
        Assert.Equal(first.Stage.Describe(), second.Stage.Describe());
    }

    [Fact]
    public void ADirectionCanWaitForTheTaskOfAGame()
    {
        TestDirections directions = new();
        SceneReader reader = Begin(CreateSettings() with { Directions = directions });
        ReadUntilChoice(reader);
        Step(reader, Nothing, 20);
        reader.Step(Press);
        HoldTask task = Assert.IsType<HoldTask>(reader.Task);

        Step(reader, Press, 5);
        Assert.False(reader.IsBoxVisible);
        Assert.Same(task, reader.Task);
        Assert.False(LockDirection.IsLocked(reader.Stage, "smith"));

        Step(reader, new SceneInput(default) { IsGoOnDown = true }, HoldTask.StepsToHold);

        Assert.Null(reader.Task);
        Assert.Contains(directions.Handled, direction => direction is LockDirection);
        Assert.Equal("It is heavy.", reader.Progress.Line?.Says);
        Assert.True(reader.IsBoxVisible);
        Assert.False(reader.Stage.Has("smith"));
    }

    [Fact]
    public void GoingBackLeavesATaskAndShowsTheChoiceAgain()
    {
        SceneReader reader = Begin(CreateSettings() with { Directions = new TestDirections() });
        ReadUntilChoice(reader);
        Step(reader, Nothing, 20);
        reader.Step(Press);
        Assert.NotNull(reader.Task);

        reader.Step(new SceneInput(default, SceneCommand.GoBack));

        Assert.Null(reader.Task);
        Assert.True(reader.HasJumped);
        Assert.Equal(2, reader.Box.Choices.Count);
        Assert.True(reader.Stage.Has("smith"));
    }

    /// <summary>Whoever stops while something happens before the words has to see the rest of it later.</summary>
    [Fact]
    public void AStoryThatIsSavedWhileDirectionsHappenGoesOnWithTheOnesThatAreLeft()
    {
        TestDirections directions = new();
        ReadLines readLines = new(new SafePlayerFiles(PlayerFiles.InMemory()));
        SceneReaderSettings settings = CreateSettings() with { Directions = directions, ReadLines = readLines };
        SceneReader first = Begin(settings);
        Assert.True(first.IsTimeToSave);
        Assert.Empty(first.Progress.ListSaid());

        // People have come in and the reader waits. Only the knock is still to come, and then the words.
        SceneReader second = Restart(first, settings);

        Assert.False(second.WasLineRead);
        Assert.False(second.CanSkip);
        Assert.Equal(first.Stage.Describe(), second.Stage.Describe());
        Assert.True(second.IsBoxVisible);
        Assert.Equal(1, directions.Handled.Count(direction => direction.PlaySound == "knock"));
        Assert.Equal(1, directions.Handled.Count(direction => direction.Enter == "smith"));
        Assert.Equal(["Hello."], second.Progress.ListSaid().Select(said => said.Text));
        Assert.True(readLines.WasRead("day", new ConversationPlace("hello", 0)));

        // Once the words have begun, they are what a saved story begins with.
        SceneReader third = Restart(second, settings);
        Assert.True(third.IsBoxVisible);
        Assert.True(third.WasLineRead);
    }

    [Fact]
    public void ATaskIsWaitingAfterLoadingUntilItIsDoneAndThenNeverAgain()
    {
        TestDirections directions = new();
        SceneReaderSettings settings = CreateSettings() with { Directions = directions };
        SceneReader first = Begin(settings);
        ReadUntilChoice(first);
        Step(first, Nothing, 20);
        first.Step(Press);
        Assert.NotNull(first.Task);
        Assert.True(first.IsTimeToSave);

        SceneReader second = Restart(first, settings);
        Assert.IsType<HoldTask>(second.Task);
        Assert.False(LockDirection.IsLocked(second.Stage, "smith"));
        Step(second, new SceneInput(default) { IsGoOnDown = true }, HoldTask.StepsToHold - 1);
        Assert.False(second.IsTimeToSave);
        second.Step(new SceneInput(default) { IsGoOnDown = true });
        Assert.Null(second.Task);
        Assert.True(second.IsTimeToSave);

        SceneReader third = Restart(second, settings);
        Assert.Null(third.Task);
        Assert.Equal("It is heavy.", third.Progress.Line?.Says);
        Assert.Equal(1, directions.Handled.Count(direction => direction is LockDirection));
    }

    /// <summary>A direction that waits after a task can be the moment when the player stops.</summary>
    [Fact]
    public void ATaskThatIsDoneIsNotAskedForAgainWhileOtherDirectionsAreLeft()
    {
        Story story = Create(("scene", LastScene("end", ("hello", Say("end", Line(
            "smith", "Hm.", [.. Arrive, new LockDirection { Lock = "smith" }, new StageDirection { Wait = 1f }, new StageDirection { Leave = "heroine" }]))))));
        SceneReaderSettings settings = CreateSettings() with { Directions = new TestDirections() };
        SceneReader first = new(StoryProgress.Begin(story), settings, isNew: true);
        Step(first, new SceneInput(default) { IsGoOnDown = true }, HoldTask.StepsToHold);
        Assert.Null(first.Task);
        Assert.False(first.IsBoxVisible);

        SceneReader second = Restart(first, settings, story);

        Assert.Null(second.Task);
        Assert.True(LockDirection.IsLocked(second.Stage, "smith"));
        Step(second, Nothing, 70);
        Assert.False(second.Stage.Has("heroine"));
        Assert.True(second.IsBoxVisible);
    }

    [Fact]
    public void GoingBackFromWaitingDirectionsLeavesNothingToHappen()
    {
        SceneReaderSettings settings = CreateSettings() with { Directions = new TestDirections() };
        SceneReader reader = Begin(settings);
        ReadUntilChoice(reader);
        Step(reader, Nothing, 20);
        reader.Step(Press);

        reader.Step(new SceneInput(default, SceneCommand.GoBack));

        Assert.True(reader.IsTimeToSave);
        Assert.Null(reader.Progress.Position.DirectionsDone);
        Assert.Equal(2, Restart(reader, settings).Progress.Conversation.Choices.Count);
    }

    [Fact]
    public void AnotherStyleKeepsTheLine()
    {
        SceneReader reader = Begin(CreateSettings());
        reader.Step(Press);

        reader.Restyle(CreateSettings() with { Box = Box with { Width = 300f } });

        Assert.Equal("Hello.", reader.Progress.Line?.Says);
        Assert.True(reader.Box.Text.IsComplete);
        reader.Step(Press);
        Assert.Equal("Is that my bucket?", reader.Progress.Line?.Says);
    }

    [Fact]
    public void AStoryThatIsOverCannotBeRead()
    {
        SceneReader reader = Begin(CreateSettings());

        while (reader.Progress.Ending is null)
        {
            Step(reader, Press, 1);
            Step(reader, Nothing, 20);
        }

        Assert.Throws<ArgumentException>(() => new SceneReader(reader.Progress, CreateSettings(), isNew: false));
    }

    [Fact]
    public void ALineOnThePageIsSaidAgain()
    {
        TestSpeaker speaker = new();
        SceneReader reader = Begin(CreateSettings());
        ReadUntilChoice(reader);
        SaidPage page = new(reader.Progress.ListSaid(), PageStyle, Box, speaker);
        SaidPage silent = new(reader.Progress.ListSaid(), PageStyle, Box);
        Assert.Equal(1, page.List.Selected);

        page.Step(new MenuInput { IsUpPressed = true, IsSelectPressed = true });
        silent.Step(new MenuInput { IsUpPressed = true, IsSelectPressed = true });

        Assert.Equal(["well: Hello."], speaker.Said);
        Assert.Equal("Hello.", page.SaidAgain?.Text);
        Assert.Null(silent.SaidAgain);
    }

    [Fact]
    public void ThePageIsEmptyBeforeTheFirstLine()
    {
        TestSpeaker speaker = new();
        SaidPage page = new(Begin(CreateSettings()).Progress.ListSaid(), PageStyle, Box, speaker);

        page.Step(new MenuInput { IsUpPressed = true, IsSelectPressed = true });

        Assert.Empty(page.Said);
        Assert.Empty(speaker.Said);
    }

    private static SaidPageStyle PageStyle { get; } = new()
    {
        Heading = "Said so far",
        Help = "Enter to hear a line again",
        Shade = Color.Black,
        X = 160f,
        HeadingTop = 20f,
        HelpTop = 668f,
        ListTop = 90f,
        Width = 960f,
        TextLines = 3,
        HeadingText = new TextStyle { LineHeight = 54f, Color = Color.White },
        HelpText = new TextStyle { LineHeight = 26f, Color = Color.White },
        Words = new TextStyle { LineHeight = 32f, Color = Color.White },
        AnswerColor = Color.White,
        List = new ScrollingListStyle
        {
            VisibleLines = 4,
            RowHeight = 142f,
            RowMargin = 14f,
            Text = new TextStyle { LineHeight = 32f, Color = Color.White },
            SelectedColor = Color.White,
            SelectedRowColor = Color.Black,
            BarWidth = 12f,
            BarColor = Color.Black,
            BarThumbColor = Color.White,
        },
    };

    private static SceneReaderSettings CreateSettings()
    {
        return new SceneReaderSettings
        {
            Box = Box,
            Font = Font,
            StepsPerSecond = StepsPerSecond,
            SelfReading = new SelfReadingSettings { SecondsAfterLine = 1f, SecondsPerSilentLetter = 0.05f },
        };
    }

    private static SceneReader Begin(SceneReaderSettings settings)
    {
        return new SceneReader(StoryProgress.Begin(Bucket), settings, isNew: true);
    }

    /// <summary>Saves the story in a file and goes on with it, as after closing the game.</summary>
    private static SceneReader Restart(SceneReader reader, SceneReaderSettings settings, Story? story = null)
    {
        PlayerFiles files = PlayerFiles.InMemory();
        new StoryBook(files).Save(0, reader.Progress.Position, "Test");
        StoryPosition saved = new StoryBook(files).Load(0)!;
        return new SceneReader(StoryProgress.Continue(story ?? Bucket, saved), settings, isNew: false);
    }

    private static void ReadUntilChoice(SceneReader reader)
    {
        for (int press = 0; press < 20 && reader.Box.Choices.Count == 0; press++)
        {
            reader.Step(Press);
        }

        Assert.NotEmpty(reader.Box.Choices);
    }

    private static void Step(SceneReader reader, SceneInput input, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            reader.Step(input);
        }
    }

    /// <summary>A voice that speaks until it is told to stop.</summary>
    private sealed class TestSpeaker : ILineSpeaker
    {
        public List<string> Said { get; } = [];

        public bool IsSpeaking { get; private set; }

        public int CharactersBegun { get; set; }

        public bool Say(StoryLine line, string? place)
        {
            Said.Add($"{place}: {line.Says}");
            CharactersBegun = 0;
            IsSpeaking = true;
            return true;
        }

        public void Stop()
        {
            IsSpeaking = false;
        }
    }

    private sealed class TestDirections : IDirectionHandler
    {
        public List<StageDirection> Handled { get; } = [];

        public void Handle(StageDirection direction, Stage stage)
        {
            Handled.Add(direction);
        }

        public ISceneTask? CreateTask(StageDirection direction, Stage stage)
        {
            return direction is LockDirection { Lock: not null } ? new HoldTask() : null;
        }
    }

    /// <summary>The player holds a button for a moment.</summary>
    private sealed class HoldTask : ISceneTask
    {
        public const int StepsToHold = 30;
        private int stepsHeld;

        public bool Step(in SceneInput input, bool isReadingBySelf)
        {
            stepsHeld += input.IsGoOnDown ? 1 : 0;
            return stepsHeld >= StepsToHold;
        }
    }
}
