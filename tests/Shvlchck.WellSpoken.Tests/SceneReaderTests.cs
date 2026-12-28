// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Audio;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Playback;
using Shvlchck.Graphics;
using Shvlchck.Scenes;
using Shvlchck.Voices;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests how the real scene is told: the words with the voice, the buttons, saving and skipping.</summary>
public sealed class SceneReaderTests
{
    private const int StepsPerSecond = 60;

    [Fact]
    public void TheWordsAppearTogetherWithTheVoice()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(reader => reader.Progress.Line?.Who == "smith");
        SceneReader reader = game.GetReader();
        game.Play("wait 40 steps");
        Assert.Equal("smith", reader.Speaker);
        HashSet<int> shown = [];

        while (!reader.Box.Text.IsComplete)
        {
            shown.Add(reader.Box.Text.LettersShown);
            game.Play("wait 1 step");
        }

        // Words come as a whole, so there are not more different texts than words.
        int words = reader.Progress.Line!.Says.Split(' ').Length;
        Assert.InRange(shown.Count, words / 2, words + 1);
        PlayedSound voice = game.PlayedSounds.Last(sound => sound.IsVoice);
        Assert.Equal("smith", voice.File);
        Assert.Null(voice.StoppedStep);
    }

    [Fact]
    public void WithoutVoicesTheWordsHaveTheirOwnSpeed()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        SwitchVoicesOff(game);
        game.ReadUntil(reader => reader.Progress.Line?.Who == "smith");
        SceneReader reader = game.GetReader();
        game.Play("wait 60 steps");

        Assert.InRange(reader.Box.Text.LettersShown, 5, reader.Progress.Line!.Says.Length - 1);
        Assert.DoesNotContain(game.PlayedSounds, sound => sound.IsVoice);
    }

    [Fact]
    public void TheButtonFirstFinishesTheLineAndItsVoiceAndThenGoesOn()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(reader => reader.Progress.Line?.Who == "smith");
        SceneReader reader = game.GetReader();
        game.Play("wait 40 steps");
        string line = reader.Progress.Line!.Says;

        game.Play("press go-on");

        Assert.True(reader.Box.Text.IsComplete);
        Assert.Equal(line, reader.Progress.Line!.Says);
        game.Play("wait 20 steps");
        Assert.NotNull(game.PlayedSounds.Last(sound => sound.IsVoice).StoppedStep);

        game.Play("press go-on");

        Assert.NotEqual(line, reader.Progress.Line!.Says);
    }

    [Fact]
    public void TheBoxIsAwayWhileTheStageMovesAndTheButtonEndsTheWaiting()
    {
        using HeadlessGame<WellSpokenGame> waiting = GameSteps.StartReading();
        using HeadlessGame<WellSpokenGame> hurried = GameSteps.StartReading();
        Assert.False(waiting.GetReader().IsBoxVisible);
        Assert.Equal("well", waiting.GetReader().Stage.Place);

        waiting.Play("wait 40 steps");
        Assert.False(waiting.GetReader().IsBoxVisible);
        waiting.Play("wait 20 steps");
        hurried.Play("press go-on");

        Assert.True(waiting.GetReader().IsBoxVisible);
        Assert.True(hurried.GetReader().IsBoxVisible);
    }

    /// <summary>For every line of the first scene: stop there, start the game again, and go on.</summary>
    /// <remarks>The whole story would take minutes here. <see cref="StoryProgressTests"/> does it without the game around it.</remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ContinuingAfterARestartAtEveryLineLeadsToTheSamePlace(int answer)
    {
        using HeadlessGame<WellSpokenGame> whole = GameSteps.StartReading();
        whole.ReadUntil(IsInTheSecondScene, answer);
        string end = DescribeEnd(whole.GetReader().Progress);
        PlayerFiles files = PlayerFiles.InMemory();
        bool isOver = false;

        for (int line = 0; !isOver; line++)
        {
            using HeadlessGame<WellSpokenGame> before = GameSteps.StartReading(files);
            string place = before.GetPlace();

            // The menu goes on with the saved story, at exactly the line where the last game was closed.
            using HeadlessGame<WellSpokenGame> after = GameSteps.StartReading(files);
            Assert.Equal(place, after.GetPlace());
            Assert.Equal(after.GetReader().Progress.Stage.Describe(), after.GetReader().Stage.Describe());

            // Each line is saved, so the next round goes on one line later.
            after.ReadLine(answer);
            isOver = IsInTheSecondScene(after.GetReader());
            Assert.True(line < 100);

            if (isOver)
            {
                Assert.Equal(end, DescribeEnd(after.GetReader().Progress));
            }
        }
    }

    /// <summary>For every line: go back to the last choice, skip what was read, and read to the end.</summary>
    /// <remarks>The reader is alone here, because the music and menus of a whole game would make this take a minute.</remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void GoingBackAndSkippingAtEveryLineLeadsToTheSameEnd(int answer)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        SoundMixer mixer = new() { VoicesVolume = 0f };
        LineSpeaker speaker = new(data, TestFiles.Game, mixer);
        ReadLines readLines = new(new SafePlayerFiles(PlayerFiles.InMemory()));
        Font font = Font.Load(data, TestFiles.Game.Reading.Box.Font, graphics: null);
        SceneReader first = Begin();
        ReadToTheEnd(first, answer);
        string end = DescribeEnd(first.Progress);
        int lineCount = first.Progress.ListSaid().Count(said => said.Line is not null);

        for (int line = 0; line < lineCount; line++)
        {
            SceneReader reader = Begin();

            for (int read = 0; read < line; read++)
            {
                ReadLine(reader, answer);
            }

            SkipToChoiceOrEnd(reader, SceneCommand.GoBack);
            SkipToChoiceOrEnd(reader, SceneCommand.Skip);
            Assert.NotEmpty(reader.Box.Choices);
            ReadLine(reader, answer);
            SkipToChoiceOrEnd(reader, SceneCommand.Skip);
            ReadToTheEnd(reader, answer);
            Assert.Equal(end, DescribeEnd(reader.Progress));
        }

        SceneReader Begin()
        {
            SceneReaderSettings settings = new()
            {
                Box = TestFiles.Game.Reading.Box,
                Font = font,
                SelfReading = TestFiles.Game.Reading.SelfReading,
                StepsPerSecond = StepsPerSecond,
                ReadLines = readLines,
                Speaker = speaker,
                Directions = new SceneDirections(TestFiles.Game, speaker, StepsPerSecond),
            };
            return new SceneReader(StoryProgress.Begin(TestFiles.Game.Story), settings, isNew: true);
        }
    }

    [Fact]
    public void OnlyLinesThatWereReadBeforeCanBeSkipped()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading(files);
        Assert.False(game.GetReader().CanSkip);
        game.Play("press skip");
        Assert.False(game.GetReader().IsSkipping);
        game.ReadLine();
        game.ReadLine();

        // A line counts as read once its words begin, so everybody has to come in first.
        game.Play("wait 60 steps");
        Assert.True(game.GetReader().IsBoxVisible);
        string newest = game.GetReader().Progress.Line!.Says;

        // The player starts the game again and begins anew, and the read lines are still known.
        using HeadlessGame<WellSpokenGame> again = GameSteps.Start(files);
        again.Play("press menu-down\npress menu-select\npress skip");
        Assert.True(again.GetReader().IsSkipping);
        again.Play("wait 60 steps");

        // The line where the first game stopped was begun there, so it was read. The one after it is new.
        Assert.False(again.GetReader().IsSkipping);
        Assert.False(again.GetReader().WasLineRead);
        Assert.Equal(newest, again.GetReader().Progress.ListSaid()[^2].Text);
        Assert.DoesNotContain(again.PlayedSounds, sound => sound.File == "smith");
    }

    [Fact]
    public void APressStopsTheSkipping()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadToTheEnd();
        game.Play("wait 1 step\npress menu-down\npress menu-select\npress skip\nwait 10 steps\npress go-on");
        string line = game.GetReader().Progress.Line!.Says;

        game.Play("wait 60 steps");

        Assert.False(game.GetReader().IsSkipping);
        Assert.Equal(line, game.GetReader().Progress.Line!.Says);
    }

    [Fact]
    public void ReadingBySelfWaitsForTheVoiceAndStopsAtAChoice()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.Play("press read-by-self");
        SceneReader reader = game.GetReader();

        while (reader.Box.Choices.Count == 0 && game.StepCount < 60 * StepsPerSecond)
        {
            game.Play("wait 1 step");
        }

        game.Play("wait 300 steps");

        Assert.Equal("at-the-well", reader.Progress.Conversation.Place?.Part);
        Assert.Equal(2, reader.Box.Choices.Count);

        // Every voice was heard to its end before the next one began.
        PlayedSound[] voices = [.. game.PlayedSounds.Where(sound => sound.IsVoice)];
        Assert.Equal(["heroine", "smith", "heroine", "smith"], voices.Select(voice => voice.File));
        Assert.All(voices, voice => Assert.Null(voice.StoppedStep));
        StoryLine[] lines = [.. reader.Progress.ListSaid().Select(said => said.Line!).Where(line => line.Who is not null)];

        for (int index = 0; index < voices.Length - 1; index++)
        {
            Feeling? feeling = lines[index].Feeling is string name ? TestFiles.Game.Feelings.Feelings[name] : null;
            float seconds = TestFiles.Game.Bank.MeasureSeconds(lines[index].Who!, lines[index].Says, feeling);
            Assert.True(voices[index].Step + (seconds * StepsPerSecond) < voices[index + 1].Step);
        }
    }

    /// <summary>
    /// The steps alone decide how the story goes, so it is the same on every computer. The second player also stops at a menu, which takes
    /// time but changes nothing.
    /// </summary>
    [Fact]
    public void HowTheStoryReadsFollowsOnlyFromTheSteps()
    {
        Assert.Equal(RecordReading(), RecordReading());
    }

    [Fact]
    public void ThePageWithEverythingSaidLetsAVoiceSpeakAgain()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(reader => reader.Progress.Line?.Who == "smith");
        string place = game.GetPlace();
        game.Play("wait 40 steps\npress show-said");
        SaidPage page = game.Game.Said!;
        Assert.Equal(GameScreen.Said, game.Game.Flow.Screen);
        Assert.Equal(page.Said.Count - 1, page.List.Selected);

        game.Play("press menu-up\npress menu-select\nwait 5 steps");

        Assert.Equal("Mud again. Mud all the way down.", page.SaidAgain?.Text);
        Assert.Equal("heroine", game.PlayedSounds.Last(sound => sound.IsVoice).File);

        game.Play("press menu-back");

        Assert.Null(game.Game.Said);
        Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        Assert.Equal(place, game.GetPlace());
        Assert.True(game.GetReader().Box.Text.IsComplete);
    }

    [Fact]
    public void TheMouseCanReadAnswerAndUseTheButtons()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();

        while (game.GetReader().Box.Choices.Count == 0)
        {
            Click(game, 640, 560);
        }

        game.Play("wait 20 steps");
        Click(game, 800, 412);
        Assert.Equal("ask", game.GetReader().Progress.Conversation.Place?.Part);

        // The buttons stand in a row below the words: the last choice, said so far, skipping and reading by itself.
        Click(game, 1000, 690);
        Assert.True(game.GetReader().IsReadingBySelf);
        Click(game, 280, 690);
        Assert.NotEmpty(game.GetReader().Progress.Conversation.Choices);
        Click(game, 520, 690);
        Assert.Equal(GameScreen.Said, game.Game.Flow.Screen);
        int selected = game.Game.Said!.List.Selected;
        Click(game, 500, 200);
        Assert.NotEqual(selected, game.Game.Said.List.Selected);
        Assert.NotNull(game.Game.Said.SaidAgain);
    }

    [Fact]
    public void EveryActionHasAKeyAndAGamepadButton()
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);

        // Whoever develops the game has a keyboard. The two "used" actions tell the two kinds of devices apart.
        string[] others = ["menu-click", "read-data-again", "show-people", "used-keyboard", "used-gamepad"];

        Assert.All(data.ReadInputFile()!.Actions.Where(action => !others.Contains(action.Key)), action =>
        {
            string[] controls = [.. action.Value.Select(control => control.ToString())];
            Assert.Contains(controls, control => control.StartsWith("key", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(controls, control => control.StartsWith("gamepad", StringComparison.OrdinalIgnoreCase));
        });
    }

    private static bool IsInTheSecondScene(SceneReader reader)
    {
        return reader.Progress.Scene.Name == TestFiles.Game.Story.Scenes["story/first-jar.json"].Next![0].Scene;
    }

    private static void SwitchVoicesOff(HeadlessGame<WellSpokenGame> game)
    {
        game.Game.Flow.Settings.Current = game.Game.Flow.Settings.Current with { VoicesVolume = 0 };
    }

    private static void Click(HeadlessGame<WellSpokenGame> game, int x, int y)
    {
        game.Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {x} {y}\npress menu-click"));
    }

    /// <summary>Uses a command, and waits long enough for skipping a whole scene.</summary>
    private static void SkipToChoiceOrEnd(SceneReader reader, SceneCommand command)
    {
        reader.Step(new SceneInput(default, command));

        for (int step = 0; step < 10 * StepsPerSecond; step++)
        {
            reader.Step(default);
        }
    }

    private static void ReadToTheEnd(SceneReader reader, int answer)
    {
        while (reader.Progress.Ending is null)
        {
            ReadLine(reader, answer);
        }
    }

    /// <summary>Presses the button until the next line begins. A choice needs a moment before it can be taken.</summary>
    private static void ReadLine(SceneReader reader, int answer)
    {
        ConversationPlace? place = reader.Progress.Conversation.Place;

        for (int step = 0; step < StepsPerSecond && place == reader.Progress.Conversation.Place; step++)
        {
            bool isDown = reader.Box.SelectedChoice < answer && reader.Box.Choices.Count > 0;
            reader.Step(new SceneInput(new ConversationInput(IsGoOnPressed: !isDown, IsDownPressed: isDown)));
        }
    }

    private static string DescribeEnd(StoryProgress progress)
    {
        return $"{progress.Ending}: {string.Join(' ', progress.Facts.Order())}\n{string.Join('\n', progress.ListSaid().Select(said => said.Text))}";
    }

    private static List<string> RecordReading()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.Play("press read-by-self");
        List<string> record = [];

        for (int step = 0; step < 20 * StepsPerSecond; step++)
        {
            game.Play("wait 1 step");
            record.Add($"{game.GetReader().Progress.Conversation.Place} {game.GetReader().Box.Text.LettersShown}");
        }

        return record;
    }
}
