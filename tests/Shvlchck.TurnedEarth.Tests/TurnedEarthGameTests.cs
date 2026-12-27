// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Plays the real game with its real data, without a window, with the actions of its input.json.</summary>
public sealed class TurnedEarthGameTests
{
    private const int Heroine = 0;
    private const int Smith = 1;
    private const int Rat = 2;

    [Fact]
    public void TheMouseLeadsBothSidesThroughATurn()
    {
        using HeadlessGame<TurnedEarthGame> game = StartLeadingBothSides();
        Click(game, new GridPlace(4, 7));
        Click(game, new GridPlace(8, 7));
        Assert.Equal(new GridPlace(8, 7), GetBattle(game).GetPiece(Heroine).Place);

        ClickButton(game, HudAction.EndTurn);
        ClickButton(game, HudAction.EndTurn);
        Assert.Equal(Side.Raiders, GetBattle(game).Turn);

        // The view goes to the raiders first.
        game.Play("wait 90 steps");

        // The rat goes to the heroine by itself, because she is the one who was clicked.
        Click(game, new GridPlace(12, 8));
        Click(game, new GridPlace(8, 7));
        Assert.Equal(OfferKind.Strike, game.Game.Desk.Commander.Proposal?.Kind);
        Click(game, new GridPlace(8, 7));

        Assert.Equal(4, GetBattle(game).GetPiece(Heroine).Hearts);
        Assert.True(GetBattle(game).GetPiece(Rat).IsFinished);
    }

    [Fact]
    public void TheKeysLeadATurn()
    {
        using HeadlessGame<TurnedEarthGame> game = StartLeadingBothSides();
        game.Play("press next\npress next");
        Assert.Equal((Smith, new GridPlace(3, 6)), (game.Game.Desk.Commander.Chosen, game.Game.Desk.Pointer.Tile));

        game.Play("press point-right\npress point-down\npress choose");
        Assert.Equal(new GridPlace(4, 5), GetBattle(game).GetPiece(Smith).Place);

        game.Play("press back");
        Assert.Equal(new GridPlace(3, 6), GetBattle(game).GetPiece(Smith).Place);

        game.Play("press finish\npress end-turn\npress end-turn");
        Assert.Equal(Side.Raiders, GetBattle(game).Turn);
    }

    [Fact]
    public void ARightClickAndTheButtonTakeAWayBack()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();

        foreach (string takeBack in (string[])["press back", ClickOn(game, HudAction.TakeBack)])
        {
            Click(game, new GridPlace(4, 7));
            Click(game, new GridPlace(8, 7));
            game.Play(takeBack);
            Assert.Equal(new GridPlace(4, 7), GetBattle(game).GetPiece(Heroine).Place);
        }
    }

    [Fact]
    public void AButtonNeverChoosesTheTileBelowIt()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Click(game, new GridPlace(4, 7));

        ClickButton(game, HudAction.Finish);

        Assert.Null(game.Game.Desk.Pointer.Tile);
        Assert.True(GetBattle(game).GetPiece(Heroine).IsFinished);
    }

    [Theory]
    [InlineData("hold view-right for 60 steps")]
    [InlineData("move mouse to 640 360\nwait 1 step\nmove mouse to 1279 360\nwait 60 steps")]
    public void TheViewMovesWithKeysAndWithTheMouseAtTheEdge(string script)
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Vector2 before = game.Game.Desk.View.Center;

        game.Play(script);

        // The map ends 24 tiles from the left, with one more of space.
        Assert.Equal(before with { X = 24f + 1f - 10f }, game.Game.Desk.View.Center);
    }

    [Fact]
    public void AMouseThatRestsAtTheEdgeDoesNotDisturbTheKeys()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("move mouse to 640 360\nwait 1 step\nmove mouse to 1279 360\npress point-left\nwait 30 steps");
        Vector2 center = game.Game.Desk.View.Center;

        game.Play("wait 60 steps");

        Assert.Equal(center, game.Game.Desk.View.Center);
    }

    [Fact]
    public void EscapeGoesBackFirstAndThenPauses()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Click(game, new GridPlace(4, 7));

        // The key does both of these in input.json.
        game.Play("hold back and pause for 1 step\nwait 1 step");
        Assert.Equal((GameScreen.Playing, Battle.Nobody), (game.Game.Flow.Screen, game.Game.Desk.Commander.Chosen));

        game.Play("hold back and pause for 1 step\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void NothingHappensToThePausedBattle(string pausingScript)
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play(pausingScript);
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);

        game.Play("press next\npress end-turn\npress end-turn");
        Assert.Equal((Side.Villagers, Battle.Nobody), (GetBattle(game).Turn, game.Game.Desk.Commander.Chosen));

        game.Play("press menu-select\nwait 1 step");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePauseMenuBeginsTheBattleAgain()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Click(game, new GridPlace(4, 7));
        Click(game, new GridPlace(8, 7));

        game.Play("press pause\npress menu-down\npress menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Equal(new GridPlace(4, 7), GetBattle(game).GetPiece(Heroine).Place);
    }

    [Fact]
    public void TheBattleEndsWithAResultAndCanBePlayedAgain()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = StartWonBattle(folder);

        // The last raider falls over first.
        game.Play("wait 90 steps");

        Assert.Equal(GameScreen.BattleOver, game.Game.Flow.Screen);
        Assert.Equal("The villagers won", game.Game.Flow.Menu?.Screen.Heading);
        Assert.Equal("All raiders are driven off.\nRounds: 1", game.Game.Flow.GetNote());

        game.Play("press menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Null(GetBattle(game).Winner);
    }

    [Fact]
    public void TheMenuCanQuitAndShowTheLicenses()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press pause\npress menu-up\npress menu-up");

        // Without a window nothing opens, but the game must ask for it.
        game.Play("hold menu-select for 1 step");
        Assert.True(game.Game.Flow.AreLicensesRequested);

        game.Play("wait 1 step\npress menu-down\npress menu-select");
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void AChangedSettingIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<TurnedEarthGame> game = Start(playerFiles: playerFiles))
        {
            Assert.False(game.Game.Flow.Settings.Current.IsFullScreen);
            // The settings are the fourth line of the pause menu, and full screen the third of the settings.
            game.Play("press pause\npress menu-down\npress menu-down\npress menu-down\npress menu-select\npress menu-down\npress menu-down\npress menu-select");
        }

        using HeadlessGame<TurnedEarthGame> restarted = Start(playerFiles: playerFiles);

        Assert.True(restarted.Game.Flow.Settings.Current.IsFullScreen);
    }

    [Fact]
    public void ADamagedSettingsFileNeverStopsTheGame()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-settings-");

        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "settings.json"), "this is not JSON");
            using HeadlessGame<TurnedEarthGame> game = Start(playerFiles: PlayerFiles.InFolder(folder.FullName));

            game.Play("press next");

            Assert.Equal(Heroine, game.Game.Desk.Commander.Chosen);
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void TheDataCanBeReadAgainWhileTheBattleGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = Start(folder.Data);
        Click(game, new GridPlace(4, 7));
        Click(game, new GridPlace(8, 7));
        game.Play("hold view-right for 60 steps");
        Vector2 center = game.Game.Desk.View.Center;

        folder.Replace("pieces.json", "\"size\": 1, \"hearts\": 5, \"steps\": 4", "\"size\": 1, \"hearts\": 9, \"steps\": 4");
        game.Play("press read-data-again");

        Assert.Equal((new GridPlace(8, 7), 9), (GetBattle(game).GetPiece(Heroine).Place, GetBattle(game).GetPiece(Heroine).Hearts));
        Assert.Equal(center, game.Game.Desk.View.Center);
        Assert.Equal("The data files were read again.", game.Game.Notice?.Text);

        game.Play("wait 200 steps");
        Assert.Null(game.Game.Notice);
    }

    [Fact]
    public void AnotherMapBeginsTheBattleAgain()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = Start(folder.Data);
        Click(game, new GridPlace(4, 7));
        Click(game, new GridPlace(8, 7));

        folder.Replace("battles/test-map.json", "T..S.......", "T......S...");
        game.Play("press read-data-again");

        Assert.Equal(new GridPlace(4, 7), GetBattle(game).GetPiece(Heroine).Place);
        Assert.Equal(new GridPlace(7, 6), GetBattle(game).GetPiece(Smith).Place);
        Assert.StartsWith("The map or its people have changed", game.Game.Notice?.Text);
    }

    [Fact]
    public void AMistakeInAFileLeavesEverythingAsItWas()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = Start(folder.Data);
        Click(game, new GridPlace(4, 7));

        folder.Replace("battles/test-map.json", "T..S.......", "T..?.......");
        game.Play("press read-data-again\nwait 600 steps");

        Assert.True(game.Game.Notice?.IsMistake);
        Assert.Contains("character 4 of 'rows' is '?'", game.Game.Notice?.Text);
        Assert.Equal(Heroine, game.Game.Desk.Commander.Chosen);

        folder.Replace("battles/test-map.json", "T..?.......", "T..S.......");
        game.Play("press read-data-again");

        Assert.False(game.Game.Notice?.IsMistake);
    }

    [Fact]
    public void AnExportedGameDoesNotReadItsDataAgain()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.DayMap), isExported: true);

        game.Play("press read-data-again");

        Assert.Null(game.Game.Notice);
    }

    [Fact]
    public void TheStateSaysWhoStandsWhereAndWhatIsPossible()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Click(game, new GridPlace(4, 7));
        Point(game, new GridPlace(6, 7));

        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement battle = document.RootElement.GetProperty("battle");
        JsonElement heroine = battle.GetProperty("pieces")[Heroine];

        Assert.Equal(("villagers", 1), (battle.GetProperty("turn").GetString(), battle.GetProperty("round").GetInt32()));
        Assert.Equal(("Heroine", "4,7", 5), (heroine.GetProperty("name").GetString(), heroine.GetProperty("place").GetString(), heroine.GetProperty("hearts").GetInt32()));
        Assert.StartsWith("5,7 3,7", heroine.GetProperty("canGoTo").GetString());
        Assert.Equal(string.Empty, battle.GetProperty("pieces")[Rat].GetProperty("canGoTo").GetString());
        Assert.Equal("Heroine goes there with 2 of 4 steps.", battle.GetProperty("nextPress").GetString());
        Assert.Equal("....0.............3.....", battle.GetProperty("map")[7].GetProperty("row").GetString());
    }

    /// <summary>
    /// The heroine digs with the keys and shows the danger, and then the raiders see only what they know.
    /// </summary>
    [Fact]
    public void ByNightTheKeysDigAndTheReportSaysWhatIsHidden()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.NightMap));
        Battle battle = GetBattle(game);
        Assert.True(battle.Setup.HasHiddenAreas);

        // Where she stands at first, everything around her is a road or taken.
        game.Play("press next\npress next\npress next\npress point-right\npress point-right\npress point-up\npress choose\npress choose");
        game.Play("press special\npress point-right\npress choose\npress point-left\npress point-up\npress choose");

        GridPlace heroine = battle.GetPiece(2).Place;
        Assert.Equal("Heroine", battle.Setup.Pieces[2].Name);
        Assert.Equal(Earth.Ditch, battle.GetEarth(new GridPlace(heroine.Column + 1, heroine.Row)));
        Assert.Equal(Earth.Heap, battle.GetEarth(new GridPlace(heroine.Column, heroine.Row + 1)));

        game.Play("press danger");
        Assert.True(game.Game.Desk.Commander.IsDangerShown);

        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement report = document.RootElement.GetProperty("battle");
        string seen = string.Concat(report.GetProperty("seenMap").EnumerateArray().Select(row => row.GetProperty("row").GetString()));
        string everything = string.Concat(report.GetProperty("map").EnumerateArray().Select(row => row.GetProperty("row").GetString()));
        Assert.Contains('?', seen);
        Assert.Contains('-', seen);
        Assert.Contains('^', seen);
        Assert.Contains('*', everything);
        Assert.Contains(report.GetProperty("pieces").EnumerateArray(), piece => !piece.GetProperty("isSeen").GetBoolean());
        Assert.Contains(report.GetProperty("pieces").EnumerateArray(), piece => piece.GetProperty("waitsInHole").GetBoolean());
    }

    [Fact]
    public void TheButtonsUseTheSpecialAndShowTheDanger()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        Click(game, new GridPlace(4, 7));

        ClickButton(game, HudAction.Special);
        ClickButton(game, HudAction.Danger);

        Assert.True(game.Game.Desk.Commander.IsUsingSpecial);
        Assert.True(game.Game.Desk.Commander.IsDangerShown);
    }

    [Fact]
    public void WhenTheTurnChangesTheViewGoesToWhoeverIsNext()
    {
        using HeadlessGame<TurnedEarthGame> game = StartLeadingBothSides();
        Vector2 before = game.Game.Desk.View.Center;

        game.Play("press end-turn\npress end-turn\nwait 90 steps");

        Assert.Equal(new GridPlace(12, 8), game.Game.Desk.Pointer.Tile);
        Assert.True(game.Game.Desk.View.Center.X > before.X);
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using TemporaryGameFolder folder = new();

        try
        {
            using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(
                start => new TurnedEarthGame(start, TestFiles.DayMap), data: folder.Data, canTakeScreenshots: true);
            Image first = game.TakeScreenshot();
            Click(game, new GridPlace(4, 7));
            Point(game, new GridPlace(8, 7));
            Image going = game.TakeScreenshot();
            Click(game, new GridPlace(8, 7));
            game.Play("press lead-both-sides\npress end-turn\npress end-turn");
            Click(game, new GridPlace(12, 8));
            Click(game, new GridPlace(8, 7));
            Image striking = game.TakeScreenshot();
            folder.Replace("pieces.json", "\"heartsForPushAgainst\": 1", "\"heartsForPushAgainst\": -1");
            game.Play("press read-data-again");
            Image mistake = game.TakeScreenshot();
            game.Play("press pause");
            Image paused = game.TakeScreenshot();

            Assert.All([(first, going), (going, striking), (striking, mistake), (mistake, paused)], pair => AssertDiffer(pair.Item1, pair.Item2));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    [Fact]
    public void TheComputerPlaysTheRaidersAndGivesTheTurnBack()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press end-turn\npress end-turn");
        Assert.True(game.Game.Desk.IsWatching);

        WaitForTheVillagers(game);

        Assert.Equal((Side.Villagers, 2), (GetBattle(game).Turn, GetBattle(game).Round));
        Assert.NotEqual(new GridPlace(12, 8), GetBattle(game).GetPiece(Rat).Place);
        Assert.NotEmpty(game.Game.Desk.Commander.Happened);
        Assert.True(game.Game.Desk.IsHistoryShown);

        // The next click on the map closes the list, and the key opens it again.
        Click(game, new GridPlace(4, 7));
        Assert.False(game.Game.Desk.IsHistoryShown);
        game.Play("press history");
        Assert.True(game.Game.Desk.IsHistoryShown);
        ClickButton(game, HudAction.History);
        Assert.False(game.Game.Desk.IsHistoryShown);
    }

    [Fact]
    public void ThePlayerCanMakeTheTurnFasterOrSkipIt()
    {
        long normal = CountStepsOfTheComputer("wait 1 step");
        long faster = CountStepsOfTheComputer("wait 1 step", then: "hold choose for 1 step");
        long skipped = CountStepsOfTheComputer("press end-turn");

        Assert.True(faster < normal / 2, $"{faster} steps instead of {normal}.");
        Assert.True(skipped < faster, $"{skipped} steps instead of {faster}.");
    }

    [Fact]
    public void InTheTurnOfTheComputerNothingCanBeCommanded()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press end-turn\npress end-turn");
        Vector2 center = game.Game.Desk.View.Center;

        game.Play("press next\npress choose\npress finish\npress back\nhold view-right for 5 steps");

        Assert.Equal(Battle.Nobody, game.Game.Desk.Commander.Chosen);
        Assert.Equal(new GridPlace(4, 7), GetBattle(game).GetPiece(Heroine).Place);

        // Looking around stays possible.
        Assert.True(game.Game.Desk.View.Center.X > center.X);
    }

    /// <summary>Where areas are hidden, a shorter or longer time to think would tell how much the raiders see.</summary>
    [Fact]
    public void InTheDarkTheComputerAlwaysThinksForTheSameTime()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.NightMap));
        PlanningFile planning = TestFiles.Night.Planning;
        int expected = ComputerPlayer.CountSteps(planning.GetPlannerSettings(planning.Level), planning.SituationsPerStep);

        for (int round = 0; round < 3; round++)
        {
            game.Play("press end-turn\npress end-turn");
            int steps = 0;

            while (game.Game.Desk.IsComputerThinking)
            {
                game.Play("wait 1 step");
                steps++;
            }

            // A key press may take a step of the turn already.
            Assert.InRange(steps, expected - 2, expected);
            WaitForTheVillagers(game);
        }
    }

    [Fact]
    public void ByNightTheScreenNeverShowsMoreThanTheVillagersKnow()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.NightMap));

        for (int round = 0; round < 3; round++)
        {
            game.Play("press end-turn\npress end-turn");

            while (game.Game.Desk.IsWatching)
            {
                game.Play("wait 1 step");
                Commander commander = game.Game.Desk.Commander;
                Assert.Equal(Side.Villagers, commander.View.Side);
                Assert.All(commander.Happened, done => Assert.True(done.IsSeen));

                if (game.Game.Desk.IsComputerThinking)
                {
                    Assert.Equal(TestFiles.Game.Hud.Texts.Watching.Thinking, game.Game.Desk.DescribeNow(TestFiles.Game.Hud.Texts));
                }
            }
        }
    }

    [Fact]
    public void ADevelopmentKeyShowsTheBestPlansAndTheReportHasThem()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press end-turn\npress end-turn");
        WaitForTheVillagers(game);

        game.Play("press show-plans");

        Assert.True(game.Game.Desk.ArePlansShown);
        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement computer = document.RootElement.GetProperty("battle").GetProperty("computer");
        Assert.True(computer.GetProperty("situations").GetInt32() > 0);
        JsonElement[] plans = [.. computer.GetProperty("bestPlans").EnumerateArray()];
        Assert.Equal(3, plans.Length);
        Assert.All(plans, plan => Assert.Contains("WayToGoal", plan.GetProperty("reasons").GetString()));
        Assert.Contains("Rat to", plans[0].GetProperty("commands").GetString());
    }

    [Fact]
    public void AnExportedGameHasNoKeysForWhoeverMakesIt()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.DayMap), isExported: true);

        game.Play("press lead-both-sides\npress show-plans");

        Assert.NotNull(game.Game.Desk.Computer);
        Assert.False(game.Game.Desk.ArePlansShown);
    }

    [Fact]
    public void ADevelopmentKeyBeginsTheBattleAgainstTheBadgerAndLeavesItAgain()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();

        game.Play("press fight-the-badger");
        Assert.NotEqual(Battle.Nobody, GetBattle(game).Setup.Badger);
        game.Play("press end-turn\npress end-turn");
        WaitForTheVillagers(game);

        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement badger = document.RootElement.GetProperty("battle").GetProperty("badger");
        Assert.NotEqual("None", badger.GetProperty("announces").GetString());
        Assert.NotEqual(string.Empty, badger.GetProperty("announcedTiles").GetString());
        Assert.Equal(2, badger.GetProperty("doesItInRound").GetInt32());

        game.Play("press fight-the-badger");
        Assert.Equal(Battle.Nobody, GetBattle(game).Setup.Badger);
    }

    [Fact]
    public void AnExportedGameHasNoKeyForTheBadger()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.DayMap), isExported: true);

        game.Play("press fight-the-badger");

        Assert.Equal(Battle.Nobody, GetBattle(game).Setup.Badger);
    }

    [Fact]
    public void ThePersonCanTakeTheRaidersAndGiveThemBack()
    {
        using HeadlessGame<TurnedEarthGame> game = StartLeadingBothSides();
        game.Play("press end-turn\npress end-turn\nwait 60 steps");
        Assert.Equal(Side.Raiders, GetBattle(game).Turn);

        game.Play("press lead-both-sides");
        WaitForTheVillagers(game);

        Assert.Equal((Side.Villagers, 2), (GetBattle(game).Turn, GetBattle(game).Round));
    }

    [Fact]
    public void TheLevelOfTheMenuStaysForTheNextBattleAndAfterReadingTheData()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\npress pause\nwait 1 step");
        Assert.Equal(ComputerLevel.Hard, game.Game.Desk.Level);

        game.Play("press read-data-again");
        Assert.Equal(ComputerLevel.Hard, game.Game.Desk.Level);

        game.Play("press pause\npress menu-down\npress menu-select");
        Assert.Equal(ComputerLevel.Hard, game.Game.Desk.Level);
    }

    [Fact]
    public void TheDataCanBeReadAgainInTheTurnOfTheComputer()
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press end-turn\npress end-turn\nwait 5 steps\npress read-data-again");

        WaitForTheVillagers(game);

        Assert.Equal((Side.Villagers, 2), (GetBattle(game).Turn, GetBattle(game).Round));
    }

    /// <summary>Counts the steps of a whole turn of the computer.</summary>
    /// <param name="first">What the player does at the beginning of it.</param>
    /// <param name="then">What the player does in each step after that.</param>
    private static long CountStepsOfTheComputer(string first, string then = "wait 1 step")
    {
        using HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press end-turn\npress end-turn");
        long before = game.StepCount;
        game.Play(first);

        while (game.Game.Desk.IsWatching)
        {
            game.Play(then);
        }

        return game.StepCount - before;
    }

    private static void WaitForTheVillagers(HeadlessGame<TurnedEarthGame> game)
    {
        for (int step = 0; step < 3000 && (GetBattle(game).Turn == Side.Raiders || game.Game.Desk.IsWatching); step++)
        {
            game.Play("wait 1 step");
        }
    }

    private static HeadlessGame<TurnedEarthGame> Start(GameData? data = null, PlayerFiles? playerFiles = null)
    {
        return HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.DayMap), data: data, playerFiles: playerFiles);
    }

    /// <summary>Lets one person lead the raiders too, with the development key.</summary>
    private static HeadlessGame<TurnedEarthGame> StartLeadingBothSides()
    {
        HeadlessGame<TurnedEarthGame> game = Start();
        game.Play("press lead-both-sides");
        return game;
    }

    /// <summary>The heroine stands beside the only one of the raiders, who has two hearts.</summary>
    internal static HeadlessGame<TurnedEarthGame> StartWonBattle(TemporaryGameFolder folder)
    {
        folder.Replace("battles/test-map.json", "====H======.....==b=====", "====Hr=====.....========");
        folder.Replace("battles/test-map.json", "=..r...=..::..T", "=......=..::..T");
        folder.Replace("pieces.json", "\"name\": \"Rat\", \"size\": 1, \"hearts\": 2", "\"name\": \"Rat\", \"size\": 1, \"hearts\": 1");
        HeadlessGame<TurnedEarthGame> game = Start(folder.Data);
        Click(game, new GridPlace(4, 7));
        Click(game, new GridPlace(5, 7));
        Click(game, new GridPlace(5, 7));
        return game;
    }

    private static Battle GetBattle(HeadlessGame<TurnedEarthGame> game)
    {
        return game.Game.Desk.Commander.Battle;
    }

    private static void Point(HeadlessGame<TurnedEarthGame> game, GridPlace tile)
    {
        game.Play(MoveMouseTo(tile, game.Game.Desk.View));
    }

    internal static void Click(HeadlessGame<TurnedEarthGame> game, GridPlace tile)
    {
        game.Play($"{MoveMouseTo(tile, game.Game.Desk.View)}\npress click");
    }

    private static void ClickButton(HeadlessGame<TurnedEarthGame> game, HudAction action)
    {
        game.Play(ClickOn(game, action));
    }

    private static string ClickOn(HeadlessGame<TurnedEarthGame> game, HudAction action)
    {
        // The window of game.json has the size that hud.json is made for.
        HudButton button = new HudLayout(TestFiles.Game.Hud).Buttons.Single(entry => entry.Action == action).Button;
        return $"move mouse to {button.X + 5} {button.Y + 5}\npress click";
    }

    internal static string MoveMouseTo(GridPlace tile, MapView view)
    {
        ScreenSize screen = new(1280, 720);
        Vector2 place = view.GetCamera(1f, screen).WorldToScreen(new Vector3(tile.Column + 0.5f, tile.Row + 0.5f, 0f), screen)
            ?? throw new InvalidOperationException("The tile is behind the camera.");
        return FormattableString.Invariant($"move mouse to {(int)place.X} {(int)place.Y}\nwait 1 step");
    }

    private static void AssertDiffer(Image first, Image second)
    {
        IEnumerable<(int X, int Y)> everyFourthPixel =
            from y in Enumerable.Range(0, first.Height / 4)
            from x in Enumerable.Range(0, first.Width / 4)
            select (x * 4, y * 4);
        Assert.Contains(everyFourthPixel, pixel => first.GetPixel(pixel.X, pixel.Y) != second.GetPixel(pixel.X, pixel.Y));
    }
}
