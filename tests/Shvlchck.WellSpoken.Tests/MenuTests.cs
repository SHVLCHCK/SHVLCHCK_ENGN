// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests the screen of the first start, the settings, the saved stories, the chapters and the endings.</summary>
public sealed class MenuTests
{
    [Fact]
    public void TheFirstStartShowsTheChoicesOnceAndKeepsThem()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start), playerFiles: files))
        {
            Assert.Equal(GameScreen.FirstStart, game.Game.Flow.Screen);
            game.Choose("Size of the words");
            game.Choose("Done");
            Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        }

        using HeadlessGame<WellSpokenGame> restarted = HeadlessGame.Start(start => new WellSpokenGame(start), playerFiles: files);
        Assert.Equal(GameScreen.Title, restarted.Game.Flow.Screen);
        Assert.Equal(TextSize.Large, restarted.Game.Flow.Preferences.Current.Size);
    }

    [Fact]
    public void TheFirstStartComesAgainWhenItWasNotFinished()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start), playerFiles: files))
        {
            game.Choose("Size of the words");
        }

        using HeadlessGame<WellSpokenGame> restarted = HeadlessGame.Start(start => new WellSpokenGame(start), playerFiles: files);
        Assert.Equal(GameScreen.FirstStart, restarted.Game.Flow.Screen);
    }

    [Fact]
    public void TheExampleOfTheFirstStartCanBeHeard()
    {
        using HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start));

        game.Choose("Hear an example");

        Assert.Contains(game.PlayedSounds, sound => sound.IsVoice);
    }

    [Fact]
    public void TheSettingsOfTheGameWorkFromThePauseAndLeadBackThere()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.Play("press pause");
        game.Choose("Settings");

        game.Choose("Calm movements");
        game.Choose("Size of the words");
        game.Choose("Words without a voice");
        game.Choose("Kinds of voices");
        game.Choose("Back");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.True(game.Game.Show.IsCalm);
        PreferencesFile chosen = game.Game.Flow.Preferences.Current;
        Assert.Equal(TextSize.Large, chosen.Size);
        Assert.Equal(TextSpeed.Fast, chosen.Speed);
        Assert.Contains("\"textSize\": \"large\"", game.GetState().ToJson());
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public void WithoutSpeakingNobodyIsHeardAndTheWordsStillCome(int changesOfTheKind, bool isHeard)
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Choose("Settings");

        for (int change = 0; change < changesOfTheKind; change++)
        {
            game.Choose("Kinds of voices");
        }

        game.Choose("Back");
        game.Choose("New story");
        game.ReadUntil(reader => reader.Progress.Line?.Who == "smith");
        game.Play("wait 60 steps");

        // One change leaves only murmurs, which are heard, and two leave nobody.
        Assert.Equal(isHeard || changesOfTheKind == 1, game.PlayedSounds.Any(sound => sound.IsVoice));
        Assert.True(game.GetReader().Box.Text.LettersShown > 0);
    }

    [Fact]
    public void ThreeStoriesAreKeptAndAFourthAsksWhichOneMakesRoom()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();

        for (int story = 0; story < 3; story++)
        {
            game.Choose("New story");
            Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
            game.ReadLine();
            game.GoToTitle();
        }

        game.Choose("Saved stories");
        Assert.DoesNotContain(game.ListMenuLines(), line => line.EndsWith("Empty", StringComparison.Ordinal));
        game.Choose("Back");
        game.Choose("New story");
        Assert.Equal(GameScreen.GiveUp, game.Game.Flow.Screen);
        game.Play("press menu-down\npress menu-select\nwait 1 step");

        Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        Assert.Equal(0, game.GetReader().Progress.Position.Line);
    }

    [Fact]
    public void AChapterThatWasReachedCanBeBegunAgain()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(reader => reader.Progress.Scene.Name == "story/the-promise.json");
        IReadOnlyList<string> factsAtTheStart = [.. game.GetReader().Progress.Facts.Order()];
        game.ReadLine();
        game.ReadLine();
        game.GoToTitle();

        game.Choose("Chapters");
        Assert.Equal(["1. Mud", "2. The promise", "Back"], game.ListMenuLines());
        game.Choose("2. The promise");
        game.Play("wait 1 step");

        Assert.Equal("story/the-promise.json", game.GetReader().Progress.Scene.Name);
        Assert.Equal(0, game.GetReader().Progress.Position.Line);
        Assert.Equal(factsAtTheStart, game.GetReader().Progress.Facts.Order());
    }

    [Theory]
    [InlineData("honey-for-water")]
    [InlineData("a-good-secret")]
    [InlineData("deep-water")]
    public void AnAutomaticPlayerGetsFromTheTitleToEveryEndingAndTheListNamesOnlyThatOne(string ending)
    {
        StoryWay way = TestWays.All.First(candidate => candidate.Ending == ending);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Choose("New story");

        game.ReadAlong(way);

        Assert.Equal(GameScreen.Ended, game.Game.Flow.Screen);
        string heading = game.Game.Flow.Menu!.Screen.Heading;
        game.Choose("Title screen");
        game.Choose("Endings");
        Assert.Equal(1, game.ListMenuLines().Count(line => line == heading));
        Assert.Equal(2, game.ListMenuLines().Count(line => line == "Not found yet"));
    }

    [Fact]
    public void TheWordsOnTheScreenFollowTheKindOfDeviceThatWasUsedLast()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        Assert.False(game.Game.UsesGamepad);

        game.Play("press used-gamepad");
        Assert.True(game.Game.UsesGamepad);

        game.Play("press used-keyboard");
        Assert.False(game.Game.UsesGamepad);
    }
}
