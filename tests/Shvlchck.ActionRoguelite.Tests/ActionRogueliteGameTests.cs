// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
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
    [Fact]
    public void TheTitleScreenWaitsUntilThePlayerChoosesPlay()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start();
        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

        game.Play("press menu-select");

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
    public void AKeyGoesThroughAllViewsAndAnotherThroughAllLights()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        RoomView view = game.Game.View;
        List<string> views = [view.View.Name];
        List<string> lights = [view.LightEntry.Name];

        for (int press = 0; press < 3; press++)
        {
            game.Play("press next-view\npress next-light");
            views.Add(view.View.Name);
            lights.Add(view.LightEntry.Name);
        }

        Assert.Equal((views[0], 3), (views[3], views.Distinct().Count()));
        Assert.Equal((lights[0], lights[1], 2), (lights[2], lights[3], lights.Distinct().Count()));
        Assert.Contains(view.LightEntry.Name, GetHelp(game));
    }

    [Fact]
    public void TheCameraGoesWithHerButStaysNearTheRoom()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        float before = game.Game.View.GetCamera(1f).Target.X;

        game.Play("hold move-right for 100 steps");

        float way = game.Game.View.GetCamera(1f).Target.X - before;
        Assert.InRange(way, 1f, 2.5f);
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
    public void TheRoomBeginsAgainWhenSheIsBeaten()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        RoomVisit first = game.Game.Flow.Visit;

        for (int second = 0; second < 90 && game.Game.Flow.Visit == first; second++)
        {
            game.Play("wait 60 steps");
        }

        RoomVisit next = game.Game.Flow.Visit;
        Assert.NotSame(first, next);
        Assert.True(first.Heroine.IsBeaten);
        Assert.Equal((next.Heroine.MostHealth, GameScreen.Playing), (next.Heroine.Health, game.Game.Flow.Screen));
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
        Assert.Equal(new Vector2(7.5f, 3.5f), game.Game.Flow.Visit.Feet);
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
            Assert.Contains("(V)", GetHelp(game));
            OpenKeysFromTitle(game);

            // The line "Next view" is the ninth one.
            game.Play(string.Concat(Enumerable.Repeat("press menu-down\n", 8)));
            game.Play("press menu-select\npress control keyJ\nwait 1 step");

            Assert.Contains("(J)", GetHelp(game));
        }

        using HeadlessGame<ActionRogueliteGame> restarted = Start(playerFiles);

        Assert.Contains("(J)", GetHelp(restarted));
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
                "effectsVolume", "silentInBackground", "fullScreen", "textSize", "calm", "vibration", "keys", "saveFolder", "portable",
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
        Assert.True(game.Game.Flow.Menu.GetRow(4).Bottom < 670f, "The last line covers the message below the menu.");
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

        // The line above Title screen.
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
    public void TheManualCanBeReadInAPauseWhileSheStandsStill()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPlaying();
        game.Play("hold move-right for 10 steps\npress pause");
        RoomVisit visit = game.Game.Flow.Visit;
        Vector2 feet = visit.Feet;

        game.Play("press menu-down\npress menu-select\nhold menu-down for 100 steps\npress menu-right");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press pause\npress pause");

        Assert.Equal((GameScreen.Paused, 1), (game.Game.Flow.Screen, game.Game.Flow.Menu!.SelectedIndex));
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
            using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
                start => new ActionRogueliteGame(start), canTakeScreenshots: true);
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

            Assert.All([title, contents, manual, settings, keys, playing, paused], picture => AssertShowsSomething(picture));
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
        game.Play("press menu-down\npress menu-down\npress menu-select");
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

    private static HeadlessGame<ActionRogueliteGame> StartPlaying()
    {
        HeadlessGame<ActionRogueliteGame> game = Start();
        game.Play("press menu-select");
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
