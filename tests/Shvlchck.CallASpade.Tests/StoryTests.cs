// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Saving;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests;

/// <summary>Goes from the title to the closing scene, and looks at the menu pages that tell and explain the game.</summary>
public sealed class StoryTests
{
    [Fact]
    public void TheEveningIsListenedToFromTheTitleToTheClosingScene()
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder);
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<CallASpadeGame> game = Start(folder, files);
        List<string> tunes = [];
        List<string> states = [];
        AutomaticPlayer player = new(game, usesMouse: false) { Listens = true, AfterStep = () => Note(game, states, tunes) };
        bool isEndAsked = false;

        for (int games = 0; game.Game.Flow.Menu?.Screen.Heading != "The evening is yours"; games++)
        {
            Assert.True(games < 40, "The evening does not end.");
            game.Play("press menu-select", () => Note(game, states, tunes));

            if (game.Game.Flow.Screen == GameScreen.ChoosingNeighbor)
            {
                game.Play("press menu-select", () => Note(game, states, tunes));
            }

            Assert.True(games > 0 || game.Game.Flow.Screen == GameScreen.Talking, "The first game does not begin with the story.");
            player.Talk();
            player.PlayToTheEnd();
            isEndAsked |= game.Game.Music!.IsEnding;
        }

        game.Play("wait 3000 steps", () => isEndAsked |= game.Game.Music!.IsEnding);

        Assert.All(["Baker", "Beekeeper", "Smith", "Grandmother", "Badger"], speaker => Assert.Contains(speaker, player.Heard));
        Assert.True(isEndAsked, "The song is not asked to end after the closing scene.");
        Assert.True(new EveningBook(files).IsStoryHeard);
        Assert.Contains("villagers", states);
        Assert.Contains("badger", states);
        Assert.Contains("knock", tunes);
        Assert.Contains("won", tunes);
        Assert.Contains("treasure", tunes);
        Assert.Contains("lastCard", tunes);
    }

    [Fact]
    public void TheStoryAtTheDoorIsOnlyToldOnce()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());
        game.Play("press menu-select");
        Assert.True(game.Game.CurrentTalk is not null);
        game.SkipTalk();
        game.Play("press pause\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-select");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void GivingUpCountsAsALostGameAndTheFirstGameCanBeLearnedAgain()
    {
        using TemporaryGameFolder folder = new();
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<CallASpadeGame> game = Start(folder, files);
        game.Play("press menu-select");
        game.SkipTalk();
        Assert.True(game.Game.Desk.Match.IsLesson);

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select");

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        EveningBook book = new(files);
        Assert.Equal((0, 1, false), (book.Won, book.Lost, book.IsLessonDone));
        Assert.Null(book.Running);
    }

    [Fact]
    public void TheStoryCanBeHeardAgainFromTheTitle()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());

        List<string> tunes = [];

        game.Play("press menu-down\npress menu-select", () => Note(game, [], tunes));

        Assert.Equal(GameScreen.Talking, game.Game.Flow.Screen);
        Assert.Equal(["knock"], tunes);
        game.SkipTalk();
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheRulesHaveTwoPagesAndLeadBackToTheMenu()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());

        game.Play("press menu-down\npress menu-down\npress menu-select");
        Assert.Equal(GameScreen.ReadingRules, game.Game.Flow.Screen);
        game.Play("press menu-select");
        Assert.Equal(GameScreen.ReadingMoreRules, game.Game.Flow.Screen);
        game.Play("press menu-back\npress menu-back");

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheLinesDuringAGameCanBeSwitchedOffAndStayOff()
    {
        using TemporaryGameFolder folder = new();
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<CallASpadeGame> game = Start(folder, files);

        // The settings are the fourth line of the title, and the lines the fifth of the settings.
        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select");
        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-select");

        Assert.True(new EveningBook(files).IsQuiet);
    }

    [Fact]
    public void ASoundFollowsThePictureAndAContinuedGameDoesNotReplayThem()
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder);
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<CallASpadeGame> game = Start(folder, files))
        {
            Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/crackle.wav" && sound.IsLoop);
            game.Play("press menu-select");
            game.SkipTalk();
            game.Play("wait 90 steps");
            Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/shuffle.wav");
            Assert.DoesNotContain(game.PlayedSounds, sound => sound.File.StartsWith("sounds/dig", StringComparison.Ordinal));
            AutomaticPlayer player = new(game, usesMouse: false);
            player.PlayACard();
            game.Play("wait 200 steps");
            player.PlayACard();
            game.Play("wait 300 steps");
            Assert.Contains(game.PlayedSounds, sound => sound.File.StartsWith("sounds/drop", StringComparison.Ordinal));
            Assert.Contains(game.PlayedSounds, sound => sound.File.StartsWith("sounds/dig", StringComparison.Ordinal));
        }

        using HeadlessGame<CallASpadeGame> second = Start(folder, files);
        second.Play("press menu-select\nwait 200 steps");

        Assert.Equal(GameScreen.Playing, second.Game.Flow.Screen);
        Assert.DoesNotContain(second.PlayedSounds, sound => sound.File.StartsWith("sounds/dig", StringComparison.Ordinal));
        Assert.DoesNotContain(second.PlayedSounds, sound => sound.File.StartsWith("sounds/drop", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 100, false)]
    [InlineData(0, 0, true)]
    public void TheSoundOfTheEndIsOnlyHeardWithoutMusic(int first, int musicLeft, bool isHeard)
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder);
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());

        if (musicLeft == 0)
        {
            game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select");
            game.Play(string.Join("\n", Enumerable.Repeat("press menu-left", 20)) + "\npress menu-back");
        }

        game.Game.BeginMatch(new MatchSetup(first, first, Lender: null, IsEvening: false, IsLesson: false));
        new AutomaticPlayer(game, usesMouse: false).PlayToTheEnd();

        Assert.Equal(isHeard, game.PlayedSounds.Any(sound => sound.File is "sounds/won.wav" or "sounds/lost.wav"));
    }

    [Fact]
    public void TheBadgerHasItsOwnMusic()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());
        game.Game.BeginMatch(new MatchSetup(4, 4, Lender: 1, IsEvening: false, IsLesson: false));
        List<string> states = [];

        game.Play("wait 60 steps", () => Note(game, states, []));

        Assert.Contains("badger", states);
        Assert.DoesNotContain("villagers", states);
    }

    /// <summary>The whole evening, line by line, and then the game against the badger.</summary>
    [Fact]
    public void TheMusicOfTheEveningChangesInTheSameStepsAsEver()
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder);
        using HeadlessGame<CallASpadeGame> game = Start(folder, PlayerFiles.InMemory());
        MusicRecording recording = new(() => (game.Game.Music!.Player, game.Game.Music.Volume));
        AutomaticPlayer player = new(game, usesMouse: false) { Listens = true, AfterStep = Listen };
        game.Play("wait 30 steps", Listen);

        for (int games = 0; games < 40 && game.Game.Flow.Menu?.Screen.Heading != "The evening is yours"; games++)
        {
            game.Play("press menu-select", Listen);

            if (game.Game.Flow.Screen == GameScreen.ChoosingNeighbor)
            {
                game.Play("press menu-select", Listen);
            }

            player.Talk();
            player.PlayToTheEnd();
        }

        game.Play("wait 3000 steps\npress menu-select\nwait 300 steps", Listen);
        recording.AssertIsAsSaved("Shvlchck.CallASpade.Tests", "evening");

        void Listen()
        {
            recording.Listen(game.StepCount);
        }
    }

    private static void Note(HeadlessGame<CallASpadeGame> game, List<string> states, List<string> tunes)
    {
        if (game.Game.Music!.RequestedState is string state)
        {
            states.Add(state);
        }

        if (game.Game.Music.RequestedTune is string tune)
        {
            tunes.Add(tune);
        }
    }

    private static void MakeTheComputerQuick(TemporaryGameFolder folder)
    {
        folder.Replace("planning.json", "\"level\": \"normal\"", "\"level\": \"easy\"");
        folder.Replace("planning.json", "\"thinkSeconds\": 0.9, \"showSeconds\": 1.3, \"nextSeconds\": 0.6", "\"thinkSeconds\": 0, \"showSeconds\": 0.05, \"nextSeconds\": 0.05");
    }

    private static HeadlessGame<CallASpadeGame> Start(TemporaryGameFolder folder, PlayerFiles files)
    {
        return HeadlessGame.Start(start => new CallASpadeGame(start), seed: 1, data: folder.Data, playerFiles: files);
    }
}
