// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Starter;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Starter.Tests;

/// <summary>Plays the real game with its real data, without a window.</summary>
public sealed class StarterGameTests
{
    [Fact]
    public void TheTitleScreenWaitsUntilThePlayerChoosesPlay()
    {
        using HeadlessGame<StarterGame> game = Start();
        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

        game.Play("press menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Null(game.Game.Flow.Menu);
    }

    [Fact]
    public void TheThingGoesWhereThePlayerSteers()
    {
        using HeadlessGame<StarterGame> game = StartRound();

        game.Play("hold move-right for 10 steps");
        Vector2 afterRight = game.Game.Flow.Match.Position;
        game.Play("hold move-up for 10 steps");
        Vector2 afterUp = game.Game.Flow.Match.Position;

        Assert.True(afterRight is { X: > 0f, Y: 0f });
        Assert.Equal(afterRight.X, afterUp.X);
        Assert.True(afterUp.Y > 0f);
    }

    [Fact]
    public void TwoKeysAtOnceAreNotFaster()
    {
        using HeadlessGame<StarterGame> straight = StartRound();
        using HeadlessGame<StarterGame> diagonal = StartRound();

        straight.Play("hold move-right for 10 steps");
        diagonal.Play("hold move-right and move-up for 10 steps");

        Assert.Equal(
            straight.Game.Flow.Match.Position.Length(), diagonal.Game.Flow.Match.Position.Length(), tolerance: 0.001f);
    }

    [Fact]
    public void RunningIntoAnEdgeStopsTheThingAndSoundsOnce()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        Match match = game.Game.Flow.Match;

        while (match is { Bumps: 0, IsOver: false })
        {
            game.Play("hold move-right for 1 step");
        }

        Vector2 atTheEdge = match.Position;
        Assert.Contains(
            game.PlayedSounds, sound => sound is { File: "sounds/bump.wav", Volume: > 0f } && sound.Step == game.StepCount);
        game.Play("hold move-right for 30 steps");

        Assert.Equal((atTheEdge, 1), (match.Position, match.Bumps));
        Assert.Single(game.PlayedSounds);
    }

    [Fact]
    public void SlidingAlongAnEdgeIntoACornerIsOneMoreBump()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        Match match = game.Game.Flow.Match;

        while (match is { Bumps: 0, IsOver: false })
        {
            game.Play("hold move-up for 1 step");
        }

        while (match is { Bumps: 1, IsOver: false })
        {
            game.Play("hold move-up and move-right for 1 step");
        }

        game.Play("hold move-up and move-right for 30 steps");

        Assert.Equal(2, match.Bumps);
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void APausedRoundStandsStillUntilThePlayerGoesOn(string pausingScript)
    {
        using HeadlessGame<StarterGame> game = StartRound();
        game.Play(pausingScript);
        Match match = game.Game.Flow.Match;
        (Vector2 Position, float SecondsLeft) paused = (match.Position, match.SecondsLeft);

        game.Play("hold move-right for 30 steps");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(paused, (match.Position, match.SecondsLeft));

        game.Play("press menu-select\nwait 1 step");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Same(match, game.Game.Flow.Match);
        Assert.True(match.SecondsLeft < paused.SecondsLeft);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("menu-back")]
    public void TheButtonThatLeavesThePauseMenuGoesOnWithTheRound(string action)
    {
        using HeadlessGame<StarterGame> game = StartRound();
        game.Play("press pause");

        game.Play($"press {action}");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePauseMenuLeadsBackToTheTitleScreen()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        game.Play("hold move-right for 10 steps\npress pause");

        // The last line of the pause menu.
        game.Play("press menu-up\npress menu-select");

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Equal(Vector2.Zero, game.Game.Flow.Match.Position);
    }

    [Fact]
    public void ARoundEndsOnTheResultScreenAndCanBePlayedAgain()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        float wholeRound = game.Game.Flow.Match.SecondsLeft;

        PlayToTheEnd(game);

        Assert.Equal(GameScreen.Result, game.Game.Flow.Screen);
        Assert.Contains($": {game.Game.Flow.Match.Bumps}", game.Game.Flow.GetNote());

        game.Play("press menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Equal(0, game.Game.Flow.Match.Bumps);
        Assert.True(game.Game.Flow.Match.SecondsLeft > wholeRound - 1f);
    }

    [Fact]
    public void TheResultScreenLeadsBackToTheTitleScreen()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        PlayToTheEnd(game);

        game.Play("press menu-down\npress menu-select");

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheTitleScreenCanQuit()
    {
        using HeadlessGame<StarterGame> game = Start();

        game.Play("press menu-up\npress menu-select");

        Assert.True(game.IsClosed);
    }

    [Fact]
    public void TheLicensesCanBeOpenedFromTheTitleScreen()
    {
        using HeadlessGame<StarterGame> game = Start();

        // The line above Quit. Without a window nothing opens, but the game must ask for it.
        game.Play("press menu-up\npress menu-up");
        game.Play("hold menu-select for 1 step");

        Assert.True(game.Game.Flow.AreLicensesRequested);
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void ANewKeyIsNamedInTheHelpLineAndIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<StarterGame> game = Start(playerFiles))
        {
            Assert.DoesNotContain("J", GetHelp(game));
            OpenKeysFromTitle(game);

            // The first line is "Move up".
            game.Play("press menu-select\npress control keyJ\nwait 1 step");

            Assert.Contains("Steer with J,", GetHelp(game));
        }

        using HeadlessGame<StarterGame> restarted = Start(playerFiles);

        Assert.Contains("Steer with J,", GetHelp(restarted));
    }

    [Fact]
    public void LeavingThePagesGoesBackToTheSameLines()
    {
        using HeadlessGame<StarterGame> game = Start();
        OpenKeysFromTitle(game);
        Assert.Null(game.Game.Flow.Menu);
        Assert.Contains("\"selectedMenuItem\": \"move-up\"", game.GetState().ToJson());

        game.Play("press menu-back");
        Assert.Equal((GameScreen.Settings, "keys"), (game.Game.Flow.Screen, game.Game.Flow.SettingsPage!.SelectedName));

        game.Play("press menu-back");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Flow.SettingsPage);
        game.Play("press menu-select");
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePageForSettingsHasEveryLineThatStarterNeeds()
    {
        using HeadlessGame<StarterGame> game = Start();
        SettingsMenu page = OpenSettings(game);
        List<string> names = [];

        while (!names.Contains(page.SelectedName))
        {
            names.Add(page.SelectedName);
            game.Play("press menu-down");
        }

        Assert.Equal(
            [
                "effectsVolume", "silentInBackground", "fullScreen", "textSize", "keys", "saveFolder", "portable", "originalSettings", "back",
            ],
            names);
    }

    [Fact]
    public void LargerTextsCountInTheMenusToo()
    {
        using HeadlessGame<StarterGame> game = Start();
        float before = game.Game.Flow.Menu!.GetRow(0).Height;
        OpenSettings(game).Select("textSize");

        game.Play("press menu-right\npress menu-right\npress menu-back");

        Assert.Equal(before * 1.5f, game.Game.Flow.Menu!.GetRow(0).Height);
        Assert.True(game.Game.Flow.Menu.GetRow(4).Bottom < 670f, "The last line covers the message below the menu.");
    }

    [Fact]
    public void TheFolderOfThePlayerIsOnlyNamedWithoutAWindow()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            using HeadlessGame<StarterGame> game = Start(PlayerFiles.InFolder(folder.FullName));
            OpenSettings(game).Select("saveFolder");
            game.Play("press menu-select");

            Assert.Equal(folder.FullName, Assert.Single(game.OpenedFolders));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void StarterBecomesPortableAndGoesOnWithItsSettingsInAnotherFolder()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            string own = Path.Combine(folder.FullName, "own");
            string program = Directory.CreateDirectory(Path.Combine(folder.FullName, "program")).FullName;

            using (HeadlessGame<StarterGame> game = Start(PlayerFiles.InFolders(own, program)))
            {
                SettingsMenu page = OpenSettings(game);
                game.Play("press menu-left");
                page.Select("portable");
                game.Play("press menu-select");
                Assert.Contains("\"isPortable\": true", game.GetState().ToJson());
            }

            string moved = Path.Combine(folder.FullName, "moved");
            Directory.Move(program, moved);
            Directory.Delete(own, recursive: true);
            using HeadlessGame<StarterGame> restarted = Start(PlayerFiles.InFolders(own, moved));

            Assert.Equal(70, restarted.Game.Flow.Settings.Current.EffectsVolume);
            Assert.False(Directory.Exists(own));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void ThePageForSettingsCanBeOpenedInAPauseWhileTheRoundStandsStill()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        game.Play("hold move-right for 10 steps\npress pause");
        Match match = game.Game.Flow.Match;
        float secondsLeft = match.SecondsLeft;

        // The line above Title screen.
        game.Play("press menu-up\npress menu-up\npress menu-select");
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);

        game.Play("wait 30 steps\npress pause");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Same(match, game.Game.Flow.Match);
        Assert.Equal(secondsLeft, match.SecondsLeft);
    }

    /// <summary>The gamepad has no other way through the manual than these actions.</summary>
    [Fact]
    public void TheManualOpensOnTheTitleScreenAndLeadsBackToItsLine()
    {
        using HeadlessGame<StarterGame> game = Start();

        game.Play("press menu-down\npress menu-select");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        Assert.True(game.Game.ManualPage.IsInContents);

        game.Play("press menu-down\npress menu-select");
        Assert.Equal("Controls", game.Game.ManualPage.PageTitle);
        Assert.Contains("\"manualPage\": \"Controls\"", game.GetState().ToJson());

        game.Play("press menu-back\npress menu-back");
        Assert.Equal((GameScreen.Title, 1), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
    }

    [Fact]
    public void TheManualCanBeReadInAPauseWhileTheRoundStandsStill()
    {
        using HeadlessGame<StarterGame> game = StartRound();
        game.Play("hold move-right for 10 steps\npress pause");
        Match match = game.Game.Flow.Match;
        float secondsLeft = match.SecondsLeft;

        game.Play("press menu-down\npress menu-select\nhold menu-down for 100 steps\npress menu-right");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press pause\npress pause");

        Assert.Equal((GameScreen.Paused, 1), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
        Assert.Same(match, game.Game.Flow.Match);
        Assert.Equal(secondsLeft, match.SecondsLeft);
    }

    [Fact]
    public void AChangedSettingIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int volumeBefore;

        using (HeadlessGame<StarterGame> game = Start(playerFiles))
        {
            volumeBefore = game.Game.Flow.Settings.Current.EffectsVolume;
            OpenSettings(game);
            game.Play("press menu-left");
        }

        using HeadlessGame<StarterGame> restarted = Start(playerFiles);

        Assert.True(restarted.Game.Flow.Settings.Current.EffectsVolume < volumeBefore);
    }

    [Fact]
    public void ADamagedSettingsFileNeverStopsTheGame()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-settings-");

        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "settings.json"), "this is not JSON");
            using HeadlessGame<StarterGame> game = Start(PlayerFiles.InFolder(folder.FullName));

            game.Play("press menu-select\nwait 1 step");

            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<StarterGame> game = HeadlessGame.Start(
                start => new StarterGame(start), canTakeScreenshots: true);
            Image title = game.TakeScreenshot();
            OpenSettings(game);
            Image settings = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-up\npress menu-select");
            Image contents = game.TakeScreenshot();
            game.Play("press menu-select");
            Image manual = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-back\npress menu-up");
            OpenKeysFromTitle(game);
            Image keys = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-back\npress menu-up\npress menu-up\npress menu-select");
            game.Play("hold move-right for 30 steps");
            Image playing = game.TakeScreenshot();
            game.Play("press pause");
            Image paused = game.TakeScreenshot();
            game.Play("press menu-select");
            PlayToTheEnd(game);
            Image result = game.TakeScreenshot();

            Assert.All([title, contents, manual, settings, keys, playing, paused, result], picture => AssertShowsSomething(picture));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    /// <summary>When a record in DataFiles.cs changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (RulesFile.Format.CreateSchema(), "games/Starter/src/schemas/rules.schema.json"),
            (LookFile.Format.CreateSchema(), "games/Starter/src/schemas/look.schema.json"),
            (MenusFile.Format.CreateSchema(), "games/Starter/src/schemas/menus.schema.json"));
    }

    private static HeadlessGame<StarterGame> Start(PlayerFiles? playerFiles = null)
    {
        return HeadlessGame.Start(start => new StarterGame(start), playerFiles: playerFiles);
    }

    /// <summary>Opens the page from the title screen, where the first line is selected.</summary>
    private static SettingsMenu OpenSettings(HeadlessGame<StarterGame> game)
    {
        game.Play("press menu-down\npress menu-down\npress menu-select");
        return game.Game.Flow.SettingsPage!;
    }

    private static void OpenKeysFromTitle(HeadlessGame<StarterGame> game)
    {
        OpenSettings(game).Select("keys");
        game.Play("press menu-select");
    }

    private static string GetHelp(HeadlessGame<StarterGame> game)
    {
        return game.Game.GetHelp(_ => true);
    }

    private static HeadlessGame<StarterGame> StartRound()
    {
        HeadlessGame<StarterGame> game = Start();
        game.Play("press menu-select");
        return game;
    }

    private static void PlayToTheEnd(HeadlessGame<StarterGame> game)
    {
        while (game.Game.Flow.Screen == GameScreen.Playing)
        {
            game.Play("wait 60 steps");
        }
    }

    private static void AssertShowsSomething(Image picture)
    {
        Color corner = picture.GetPixel(0, 0);

        IEnumerable<Color> everyFourthPixel =
            from y in Enumerable.Range(0, picture.Height / 4)
            from x in Enumerable.Range(0, picture.Width / 4)
            select picture.GetPixel(x * 4, y * 4);
        Assert.Contains(everyFourthPixel, color => color != corner);
    }
}
