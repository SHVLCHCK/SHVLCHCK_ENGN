// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>Plays the real game with its real data, without a window.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ActionRogueliteGameTests
{
    /// <summary>To try the hall, nobody has to play down to it, and what is saved stays as it is.</summary>
    [Fact]
    public void AGameCanBeginInOneRoomWithoutTouchingWhatIsSaved()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        TestNight.Create(files).Begin(4711);

        using (HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(start => new ActionRogueliteGame(start, "landlords-hall"), playerFiles: files))
        {
            game.Play("wait 60 steps");
            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
            Assert.NotNull(game.Game.Flow.Run.Visit.Hall);
        }

        Assert.Equal(4711, TestNight.Create(files).FindSaved()?.Number);
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => HeadlessGame.Start(start => new ActionRogueliteGame(start, "cellar")));
        Assert.Contains("'cellar'", exception.Message);
    }

    [Fact]
    public void TheTitleScreenWaitsUntilThePlayerChoosesPlay()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

        game.Play("press menu-select");

        // Play leads into the village, where she stands beside the well. Its first line climbs down.
        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
        game.Play("press pause\npress menu-select\npress menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Null(game.Game.Flow.Menu);
    }

    [Theory]
    [InlineData("move-right", 1f, 0f)]
    [InlineData("move-left", -1f, 0f)]
    [InlineData("move-up", 0f, 1f)]
    [InlineData("move-down", 0f, -1f)]
    public void SheGoesAndLooksWhereThePlayerSteers(string action, float x, float y)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        Vector2 start = game.Game.Flow.Visit.Feet;

        game.Play($"hold {action} for 15 steps");

        Vector2 way = game.Game.Flow.Visit.Feet - start;
        Assert.InRange(Vector2.Dot(way, new Vector2(x, y)), 0.5f, 1.5f);
        Assert.Equal(0f, MathF.Abs(way.X * y) + MathF.Abs(way.Y * x), 0.001f);
        Assert.Equal(new Vector2(x, y), game.Game.Flow.Visit.Heading);
    }

    [Fact]
    public void SheKeepsLookingWhereSheWentWhenSheStands()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();

        game.Play("hold move-right for 10 steps\nwait 30 steps");

        Assert.Equal(Vector2.UnitX, game.Game.Flow.Visit.Heading);
    }

    [Theory]
    [InlineData("move-up")]
    [InlineData("move-down")]
    [InlineData("move-left")]
    [InlineData("move-right")]
    public void SheNeverLeavesTheRoom(string action)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();

        game.Play($"hold {action} for 200 steps");

        Vector2 feet = game.Game.Flow.Visit.Feet;
        Assert.InRange(feet.X, 1f, 15f);
        Assert.InRange(feet.Y, 1f, 9f);
    }

    /// <summary>The hole covers the columns 3 and 4. She stands to the right of it and cannot fall in yet.</summary>
    [Fact]
    public void SheStopsAtTheHole()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();

        game.Play("hold move-down for 8 steps\nhold move-left for 120 steps");

        Assert.InRange(game.Game.Flow.Visit.Feet.X, 5f, 5.5f);
    }

    [Fact]
    public void AKeyGoesThroughAllLights()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        RoomView view = game.Game.View;
        List<string> lights = [view.LightEntry.Name];

        // The light of the level comes first, and the two that all places can have after it.
        for (int press = 0; press < 3; press++)
        {
            game.Play("press next-light");
            lights.Add(view.LightEntry.Name);
        }

        Assert.Equal((lights[0], 3), (lights[3], lights.Distinct().Count()));
        Assert.Contains(view.LightEntry.Name, GetHelp(game));
    }

    [Fact]
    public void TheCameraGoesWithHerButStaysNearTheRoom()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("wait 1 steps");
        float before = game.Game.View.GetCamera(1f).Target.X;

        game.Play("hold move-right for 100 steps");

        float way = game.Game.View.GetCamera(1f).Target.X - before;
        Assert.InRange(way, 0.8f, 2.5f);
    }

    [Fact]
    public void SheSwingsOnceForEachPress()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        int swings = 0;

        game.Play("wait 5 steps\nhold swing for 60 steps", () =>
        {
            RoomVisit visit = game.Game.Flow.Visit;
            swings += visit.Fight.Count(FightEventKind.MoveBegan, visit.Heroine);
        });

        Assert.Equal(1, swings);
    }

    [Theory]
    [InlineData("roll")]
    [InlineData("dig")]
    public void AKeyBeginsEachMove(string move)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();

        game.Play($"hold {move} for 1 step\nwait 2 steps");

        Assert.Equal(move, game.Game.Flow.Visit.Heroine.Move);
        Assert.Contains($"\"move\": \"{move}\"", game.GetState().ToJson());
    }

    [Fact]
    public void SheWakesBesideTheWellWhenSheIsBeaten()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        RoomVisit first = game.Game.Flow.Visit;

        for (int second = 0; second < 90 && game.Game.Flow.Screen == GameScreen.Playing; second++)
        {
            game.Play("wait 60 steps");
        }

        Assert.True(first.Heroine.IsBeaten);

        // First the page that says how far she came.
        Assert.Equal(GameScreen.NightBeaten, game.Game.Flow.Screen);
        game.Play("press menu-select");

        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
        Assert.True(game.Game.Flow.Village!.WokeUp);
        Assert.Null(game.Game.Flow.Run.FindSaved());
    }

    [Fact]
    public void AKeyChangesTheToolAndTheHelpLineNamesIt()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        Assert.Contains("shovel", GetHelp(game));

        game.Play("press next-tool");

        Assert.Contains("pickaxe", GetHelp(game));
        Assert.Contains("\"tool\": \"pickaxe\"", game.GetState().ToJson());
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void SheStandsStillInAPauseUntilThePlayerGoesOn(string pausingScript)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play(pausingScript);
        RoomVisit visit = game.Game.Flow.Visit;
        Vector2 paused = visit.Feet;

        game.Play("hold move-right for 30 steps");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(paused, visit.Feet);

        game.Play("press menu-select\nhold move-right for 10 steps");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Same(visit, game.Game.Flow.Visit);
        Assert.True(visit.Feet.X > paused.X);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("menu-back")]
    public void TheButtonThatLeavesThePauseMenuGoesOn(string action)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("press pause");

        game.Play($"press {action}");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePauseMenuLeadsBackToTheTitleScreen()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("hold move-right for 10 steps\npress pause");

        // The last line of the pause menu.
        game.Play("press menu-up\npress menu-select");

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void ANightCanBeLeftAndGoesOnAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int number;

        using (HeadlessGame<ActionRogueliteGame> game = Start(playerFiles))
        {
            game.Play("press menu-select\npress pause\npress menu-select\npress menu-select\nhold move-right for 10 steps");
            number = game.Game.Flow.Run.Night.Number;
        }

        using HeadlessGame<ActionRogueliteGame> restarted = Start(playerFiles);
        restarted.Play("press menu-select");
        Assert.Equal(GameScreen.Saved, restarted.Game.Flow.Screen);
        Assert.Equal(($"Night {number}", "Level 1    Room 1"), (restarted.Game.Flow.Menu!.Screen.Heading, restarted.Game.Flow.Menu.Screen.Note));

        restarted.Play("press menu-back");
        Assert.Equal(GameScreen.Title, restarted.Game.Flow.Screen);
        restarted.Play("press menu-select\npress menu-select");

        Assert.Equal((GameScreen.Playing, number), (restarted.Game.Flow.Screen, restarted.Game.Flow.Run.Night.Number));
        Assert.Equal(restarted.Game.Flow.Visit.Room.Start, restarted.Game.Flow.Visit.Feet);
        Assert.Contains($"\"night\": {number}", restarted.GetState().ToJson());
    }

    [Fact]
    public void ANewNightCanBeginInsteadOfTheSavedOne()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("press pause\npress menu-up\npress menu-select");

        // The second line gives the saved night up and leads into the village.
        game.Play("press menu-select\npress menu-down\npress menu-select");

        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
        Assert.Null(game.Game.Flow.Run.FindSaved());
    }

    [Fact]
    public void ANumberCanBeTypedAndPlayed()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
        game.Play("press menu-down\npress menu-select");
        Assert.Equal(GameScreen.Night, game.Game.Flow.Screen);

        game.Play("press digit-0\npress digit-4\npress digit-7\npress digit-1\npress digit-1");
        Assert.Contains("\"chosenNight\": 4711", game.GetState().ToJson());
        game.Play("press menu-select");

        Assert.Equal((GameScreen.Playing, 4711), (game.Game.Flow.Screen, game.Game.Flow.Run.Night.Number));
        Assert.Null(game.Game.Flow.NightPage);
    }

    [Fact]
    public void TheMapShowsInAPauseAndLeadsBackToItsLine()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select");
        Assert.Equal((GameScreen.Night, game.Game.Flow.Run.Night), (game.Game.Flow.Screen, game.Game.Flow.NightPage!.Current));

        game.Play("press menu-back");

        Assert.Equal((GameScreen.Paused, 2), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
    }

    [Fact]
    public void WhatSheHasShowsInAPauseAndLeadsBackToItsLine()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("press pause\npress menu-down\npress menu-select");
        Assert.Equal(GameScreen.Belongings, game.Game.Flow.Screen);

        game.Play("press menu-back");

        Assert.Equal((GameScreen.Paused, 1), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
    }

    [Fact]
    public void TheRopeLeadsToAMenuWithWhatHappened()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying("rope-chamber");
        game.Play("hold move-up for 40 steps\nhold move-left for 60 steps\nhold swing for 1 step");
        Assert.Equal(GameScreen.NightOver, game.Game.Flow.Screen);
        Assert.Contains("Bricks for the village: 0", game.Game.Flow.Menu!.Screen.Note);
        Assert.DoesNotContain("{", game.Game.Flow.Menu.Screen.Note);

        // The third line plays the same night again.
        int number = game.Game.Flow.Run.Night.Number;
        game.Play("press menu-down\npress menu-down\npress menu-select");

        Assert.Equal((GameScreen.Playing, number, 0), (game.Game.Flow.Screen, game.Game.Flow.Run.Night.Number, game.Game.Flow.Run.Night.Place));
    }

    /// <summary>The shapes of the next room are made in one step while the picture is dark.</summary>
    [Fact]
    public void SheGoesThroughAWayIntoTheNextRoom()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying("rope-chamber");
        RoomVisit visit = game.Game.Flow.Visit;
        float mostCover = 0f;
        bool wasDarkAtTheChange = false;

        game.Play("hold move-up for 120 steps\nwait 60 steps", () =>
        {
            NightRun run = game.Game.Flow.Run;
            mostCover = Math.Max(mostCover, run.Cover);
            wasDarkAtTheChange |= run.Visit != visit && run.Cover == 1f;
        });

        Assert.NotSame(visit, game.Game.Flow.Visit);
        Assert.Equal((1f, true, 0f), (mostCover, wasDarkAtTheChange, game.Game.Flow.Run.Cover));
        Assert.Equal((1, 0), (game.Game.Flow.Run.Place.Level, game.Game.Flow.Run.Place.Row));
    }

    [Fact]
    public void TheTitleScreenCanQuit()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();

        game.Play("press menu-up\npress menu-select");

        Assert.True(game.IsClosed);
    }

    [Fact]
    public void TheLicensesCanBeOpenedFromTheTitleScreen()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();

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

        using (HeadlessGame<ActionRogueliteGame> game = Start(playerFiles))
        {
            Assert.Contains("L: ", GetHelp(game));
            OpenKeysFromTitle(game);

            // The line "Next light" is the eleventh one.
            game.Play(string.Concat(Enumerable.Repeat("press menu-down\n", 10)));
            game.Play("press menu-select\npress control keyJ\nwait 1 step");

            Assert.Contains("J: ", GetHelp(game));
        }

        using HeadlessGame<ActionRogueliteGame> restarted = Start(playerFiles);

        Assert.Contains("J: ", GetHelp(restarted));
    }

    [Fact]
    public void LeavingThePagesGoesBackToTheSameLines()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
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
    public void ThePageForSettingsHasEveryLineThatActionRogueliteNeeds()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
        SettingsMenu page = OpenSettings(game);
        List<string> names = [];

        while (!names.Contains(page.SelectedName))
        {
            names.Add(page.SelectedName);
            game.Play("press menu-down");
        }

        Assert.Equal(
            [
                "effectsVolume", "musicVolume", "silentInBackground", "fullScreen", "textSize", "calm", "vibration", "keys", "saveFolder", "portable",
                "originalSettings", "back",
            ],
            names);
    }

    [Fact]
    public void LargerTextsCountInTheMenusToo()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
        float before = game.Game.Flow.Menu!.GetRow(0).Height;
        OpenSettings(game).Select("textSize");

        game.Play("press menu-right\npress menu-right\npress menu-back");

        Assert.Equal(before * 1.5f, game.Game.Flow.Menu!.GetRow(0).Height);
        Assert.True(game.Game.Flow.Menu.GetRow(5).Bottom < 670f, "The last line covers the message below the menu.");
    }

    [Fact]
    public void TheFolderOfThePlayerIsOnlyNamedWithoutAWindow()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            using HeadlessGame<ActionRogueliteGame> game = Start(PlayerFiles.InFolder(folder.FullName));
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
    public void ActionRogueliteBecomesPortableAndGoesOnWithItsSettingsInAnotherFolder()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            string own = Path.Combine(folder.FullName, "own");
            string program = Directory.CreateDirectory(Path.Combine(folder.FullName, "program")).FullName;

            using (HeadlessGame<ActionRogueliteGame> game = Start(PlayerFiles.InFolders(own, program)))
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
            using HeadlessGame<ActionRogueliteGame> restarted = Start(PlayerFiles.InFolders(own, moved));

            Assert.Equal(70, restarted.Game.Flow.Settings.Current.EffectsVolume);
            Assert.False(Directory.Exists(own));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void ThePageForSettingsCanBeOpenedInAPauseWhileSheStandsStill()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("hold move-right for 10 steps\npress pause");
        RoomVisit visit = game.Game.Flow.Visit;
        Vector2 feet = visit.Feet;

        // Two lines above the first one, counted around: the line above Title screen.
        game.Play("press menu-up\npress menu-up\npress menu-select");
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);

        game.Play("wait 30 steps\npress pause");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Same(visit, game.Game.Flow.Visit);
        Assert.Equal(feet, visit.Feet);
    }

    /// <summary>The gamepad has no other way through the manual than these actions.</summary>
    [Fact]
    public void TheManualOpensOnTheTitleScreenAndLeadsBackToItsLine()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();

        game.Play("press menu-down\npress menu-down\npress menu-select");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        Assert.True(game.Game.ManualPage.IsInContents);

        game.Play("press menu-down\npress menu-select");
        Assert.Equal("Controls", game.Game.ManualPage.PageTitle);
        Assert.Contains("\"manualPage\": \"Controls\"", game.GetState().ToJson());

        game.Play("press menu-back\npress menu-back");
        Assert.Equal((GameScreen.Title, 2), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
    }

    [Fact]
    public void TheManualCanBeReadInAPauseWhileSheStandsStill()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("hold move-right for 10 steps\npress pause");
        RoomVisit visit = game.Game.Flow.Visit;
        Vector2 feet = visit.Feet;

        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select\nhold menu-down for 100 steps\npress menu-right");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press pause\npress pause");

        Assert.Equal((GameScreen.Paused, 3), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
        Assert.Same(visit, game.Game.Flow.Visit);
        Assert.Equal(feet, visit.Feet);
    }

    [Fact]
    public void AChangedSettingIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int volumeBefore;

        using (HeadlessGame<ActionRogueliteGame> game = Start(playerFiles))
        {
            volumeBefore = game.Game.Flow.Settings.Current.EffectsVolume;
            OpenSettings(game);
            game.Play("press menu-left");
        }

        using HeadlessGame<ActionRogueliteGame> restarted = Start(playerFiles);

        Assert.True(restarted.Game.Flow.Settings.Current.EffectsVolume < volumeBefore);
    }

    [Fact]
    public void ADamagedSettingsFileNeverStopsTheGame()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-settings-");

        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "settings.json"), "this is not JSON");
            using HeadlessGame<ActionRogueliteGame> game = Start(PlayerFiles.InFolder(folder.FullName));

            game.Play("press menu-select\nwait 1 step");

            Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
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
            using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
                start => new ActionRogueliteGame(start), canTakeScreenshots: true);
            Image title = game.TakeScreenshot();
            OpenSettings(game);
            Image settings = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-up\npress menu-select");
            Image contents = game.TakeScreenshot();
            game.Play("press menu-select");
            Image manual = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-back\npress menu-up\npress menu-up");
            OpenKeysFromTitle(game);
            Image keys = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-back\npress menu-up\npress menu-up\npress menu-up\npress menu-select");
            Image beginning = game.TakeScreenshot();
            game.Play("press pause");
            Image village = game.TakeScreenshot();
            game.Play("press menu-select");
            Image well = game.TakeScreenshot();
            game.Play("press menu-select\nhold move-right for 30 steps");
            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
            Image playing = game.TakeScreenshot();
            game.Play("press pause");
            Image paused = game.TakeScreenshot();
            game.Play("press menu-down\npress menu-select");
            Image map = game.TakeScreenshot();

            Assert.All([title, beginning, contents, manual, settings, keys, village, well, playing, paused, map], picture => AssertShowsSomething(picture));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static HeadlessGame<ActionRogueliteGame> Start(PlayerFiles? playerFiles = null)
    {
        return HeadlessGame.Start(start => new ActionRogueliteGame(start), playerFiles: playerFiles);
    }

    /// <summary>Opens the page from the title screen, where the first line is selected.</summary>
    private static SettingsMenu OpenSettings(HeadlessGame<ActionRogueliteGame> game)
    {
        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select");
        return game.Game.Flow.SettingsPage!;
    }

    private static void OpenKeysFromTitle(HeadlessGame<ActionRogueliteGame> game)
    {
        OpenSettings(game).Select("keys");
        game.Play("press menu-select");
    }

    private static string GetHelp(HeadlessGame<ActionRogueliteGame> game)
    {
        return game.Game.GetHelp(_ => true);
    }

    /// <summary>Begins to play in a certain room, so that the tests do not depend on the night.</summary>
    private static HeadlessGame<ActionRogueliteGame> StartPlaying(string room = "first")
    {
        HeadlessGame<ActionRogueliteGame> game = Start();
        // Into the village, to the well, and down.
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");
        game.Game.Flow.Run.TryRoom(room);
        return game;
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
