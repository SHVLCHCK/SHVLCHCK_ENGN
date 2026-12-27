// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;

namespace Shvlchck.TurnedEarth.Tests.Saving;

/// <summary>Plays the game from its title: the story, what is saved and what is heard.</summary>
public sealed class StoryGameTests
{
    /// <summary>The heroine stands beside the only raider, who has one heart, so one blow wins.</summary>
    private const string SmallBattle =
        """
        {
          "formatVersion": 2,
          "title": "Small {number}",
          "hidesAreas": false,
          "goal": { "kind": "driveOffRaiders", "lastRound": 3, "text": "Drive them off.", "wonText": "Done." },
          "legend": {
            ".": { "ground": "grass" },
            "H": { "ground": "grass", "piece": "heroine", "side": "villagers" },
            "r": { "ground": "grass", "piece": "rat", "side": "raiders" }
          },
          "rows": [ "Hr..." ]
        }
        """;

    /// <summary>Picks a new game on the title and then how the computer plays.</summary>
    private const string StartNewGame = "press menu-select\nwait 1 step\npress menu-select\nwait 1 step";

    [Fact]
    public void AnAutomaticPlayerGoesFromTheTitleToTheClosingScene()
    {
        using TemporaryGameFolder folder = CreateSmallGame();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<TurnedEarthGame> game = Start(data, PlayerFiles.InMemory());
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

        game.Play(StartNewGame);

        for (int battle = 1; battle <= 3; battle++)
        {
            Assert.Null(game.Game.Notice?.Text);
            Assert.Equal($"Small {battle}", game.Game.Flow.BattleTitle);
            ReadWhatIsSaid(game);
            WinWithOneBlow(game);

            // The people speak before the result is shown.
            ReadWhatIsSaid(game);
            GameScreen result = battle == 3 ? GameScreen.Ending : GameScreen.BattleOver;
            Assert.Equal(result, game.Game.Flow.Screen);

            if (battle < 3)
            {
                game.Play("press menu-select\nwait 1 step");
            }
        }

        Assert.Equal("The End", game.Game.Flow.Menu?.Screen.Heading);
        game.Play("press menu-select\nwait 1 step");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Equal(["Small 1", "Small 2", "Small 3"], game.Game.Flow.WonBattles);
        Assert.False(game.Game.Flow.CanContinue);
    }

    [Fact]
    public void AWonBattleIsStillWonAfterARestartAndTheNextOneWaits()
    {
        using TemporaryGameFolder folder = CreateSmallGame();
        using GameData data = GameData.OpenFolder(folder.Path);
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<TurnedEarthGame> game = Start(data, playerFiles))
        {
            game.Play(StartNewGame);
            SkipWhatIsSaid(game);
            WinWithOneBlow(game);
            SkipWhatIsSaid(game);
        }

        using HeadlessGame<TurnedEarthGame> restarted = Start(data, playerFiles);
        Assert.True(restarted.Game.Flow.CanContinue);
        Assert.Equal(["Small 1"], restarted.Game.Flow.WonBattles);

        restarted.Play("press menu-select\nwait 1 step");

        // It begins with what is said before it, because nobody has done anything in it yet.
        Assert.Equal((GameScreen.Talking, "Small 2"), (restarted.Game.Flow.Screen, restarted.Game.Flow.BattleTitle));
    }

    [Fact]
    public void ABattleIsContinuedAtTheStartOfItsRound()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int round;
        GridPlace heroine;

        using (HeadlessGame<TurnedEarthGame> game = Start(data: null, playerFiles))
        {
            game.Play(StartNewGame);
            SkipWhatIsSaid(game);
            game.Play("press end-turn\npress end-turn");
            WaitForTheVillagers(game);
            round = game.Game.Desk.Commander.Battle.Round;
            heroine = game.Game.Desk.Commander.Battle.GetPiece(0).Place;
        }

        Assert.Equal(2, round);
        using HeadlessGame<TurnedEarthGame> restarted = Start(data: null, playerFiles);

        restarted.Play("press menu-select\nwait 1 step");

        Battle battle = restarted.Game.Desk.Commander.Battle;
        Assert.Equal((GameScreen.Playing, round, heroine), (restarted.Game.Flow.Screen, battle.Round, battle.GetPiece(0).Place));
    }

    [Fact]
    public void ADamagedSaveNeverStopsTheGame()
    {
        DirectoryInfo saveFolder = Directory.CreateTempSubdirectory("shvlchck-saves-");

        try
        {
            File.WriteAllText(Path.Combine(saveFolder.FullName, "progress.json"), "this is not JSON");
            File.WriteAllText(Path.Combine(saveFolder.FullName, "saved-battle.json"), "{ \"formatVersion\": 1 }");

            using HeadlessGame<TurnedEarthGame> game = Start(data: null, PlayerFiles.InFolder(saveFolder.FullName));

            Assert.Equal((GameScreen.Title, false), (game.Game.Flow.Screen, game.Game.Flow.CanContinue));
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson(), StringComparison.Ordinal);
            game.Play(StartNewGame);
            Assert.Equal(GameScreen.Talking, game.Game.Flow.Screen);
        }
        finally
        {
            saveFolder.Delete(recursive: true);
        }
    }

    /// <summary>The save could be read, and the game stopped later, when the raiders wrote down what they see.</summary>
    [Fact]
    public void ASightingOutsideTheMapDoesNotStopTheNextTurn()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<TurnedEarthGame> game = Start(data: null, playerFiles))
        {
            game.Play(StartNewGame);
            SkipWhatIsSaid(game);
        }

        BattleSaveFile saved = playerFiles.Read(BattleSaveFile.FileName, BattleSaveFile.Format)!;
        SavedSighting outside = new() { Piece = 0, Column = 0, Row = saved.Round!.Rows };
        playerFiles.Write(BattleSaveFile.FileName, saved with { Round = saved.Round with { Sightings = [outside] } }, BattleSaveFile.Format);

        using HeadlessGame<TurnedEarthGame> restarted = Start(data: null, playerFiles);
        restarted.Play("press menu-select\nwait 1 step");
        Assert.Equal(GameScreen.Playing, restarted.Game.Flow.Screen);
        restarted.Play("press end-turn\npress end-turn");
        WaitForTheVillagers(restarted);

        Assert.Equal(2, restarted.Game.Desk.Commander.Battle.Round);
    }

    [Fact]
    public void TheLevelAndCalmEffectsAreStillChosenAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<TurnedEarthGame> game = Start(data: null, playerFiles))
        {
            // Settings is the second line of a title without a saved game, and calm effects the fourth of the settings.
            game.Play("press menu-down\npress menu-select\nwait 1 step\npress menu-down\npress menu-down\npress menu-down\npress menu-select\nwait 1 step");
            Assert.True(game.Game.Light.IsCalm);
            game.Play("press menu-back\nwait 1 step\npress menu-select\nwait 1 step\npress menu-down\npress menu-select\nwait 1 step");
            Assert.Equal(ComputerLevel.Hard, game.Game.Flow.Level);
        }

        using HeadlessGame<TurnedEarthGame> restarted = Start(data: null, playerFiles);

        Assert.Equal((ComputerLevel.Hard, true, true), (restarted.Game.Flow.Level, restarted.Game.Flow.IsCalm, restarted.Game.Light.IsCalm));
    }

    [Fact]
    public void TheFirstBattleSaysEachRuleOnceWhenItIsFirstUsed()
    {
        using HeadlessGame<TurnedEarthGame> game = Start(data: null, PlayerFiles.InMemory());
        game.Play(StartNewGame);
        SkipWhatIsSaid(game);
        Assert.Null(game.Game.RuleSentence);

        GridPlace heroine = game.Game.Desk.Commander.Battle.GetPiece(0).Place;
        TurnedEarthGameTests.Click(game, heroine);
        TurnedEarthGameTests.Click(game, heroine.Next(GridDirection.Up));
        TurnedEarthGameTests.Click(game, heroine.Next(GridDirection.Up));
        game.Play("wait 1 step");

        Assert.Equal(TestFiles.Game.Story.Rules["go"], game.Game.RuleSentence);
    }

    [Fact]
    public void AClickOnTheButtonSkipsAllThatIsSaid()
    {
        using HeadlessGame<TurnedEarthGame> game = Start(data: null, PlayerFiles.InMemory());
        game.Play(StartNewGame);
        HudButton skip = TestFiles.Game.Story.Skip;

        // The window of game.json has the size that story.json is made for.
        game.Play($"move mouse to {skip.X + 5} {skip.Y + 5}\npress click\nwait 1 step");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Null(game.Game.CurrentTalk);
    }

    [Fact]
    public void AStoryThatNamesNoBattleIsAMistake()
    {
        StoryFile story = TestFiles.Game.Story with
        {
            Battles = new Dictionary<string, BattleStory> { ["battles/nowhere.json"] = new() },
            Rules = new Dictionary<string, string> { ["fly"] = "Nobody flies." },
        };

        string[] mistakes = [.. story.FindMistakes(TestFiles.Game.Battles.Battles)];

        Assert.Contains(mistakes, mistake => mistake.Contains("'battles/nowhere.json'", StringComparison.Ordinal));
        Assert.Contains(mistakes, mistake => mistake.Contains("'fly'", StringComparison.Ordinal));
        Assert.Contains(mistakes, mistake => mistake.Contains("no sentence for 'go'", StringComparison.Ordinal));
    }

    [Fact]
    public void ASoundForSomebodyWhoIsNobodyIsAMistake()
    {
        SoundsFile sounds = TestFiles.Game.Sounds with
        {
            Strikes = new Dictionary<string, SoundEntry> { ["dragon"] = TestFiles.Game.Sounds.Choose },
            Specials = new Dictionary<string, SoundEntry>(),
        };

        Assert.Contains("'dragon'", Assert.Single(sounds.FindMistakes(["heroine"])), StringComparison.Ordinal);
    }

    [Fact]
    public void TheTalkAndTheBlowsAreHeard()
    {
        using TemporaryGameFolder folder = CreateSmallGame();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<TurnedEarthGame> game = Start(data, PlayerFiles.InMemory());
        game.Play(StartNewGame);
        game.Play("wait 60 steps");

        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/talk.wav");
        SkipWhatIsSaid(game);
        WinWithOneBlow(game);

        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/menu-select.wav");
    }

    private static TemporaryGameFolder CreateSmallGame()
    {
        TemporaryGameFolder folder = new();
        string[] battles = ["orchard", "mill", "burrow"];

        // Files of their own, because look.json puts signs on the maps of the real battles.
        for (int index = 0; index < battles.Length; index++)
        {
            File.WriteAllText(
                Path.Combine(folder.Path, $"battles/small-{index + 1}.json"),
                SmallBattle.Replace("{number}", $"{index + 1}", StringComparison.Ordinal));
            folder.Replace("story.json", $"battles/{battles[index]}.json", $"battles/small-{index + 1}.json");
        }

        folder.Replace("battles.json", "\"battles/orchard.json\", \"battles/mill.json\", \"battles/burrow.json\"]", "\"battles/small-1.json\", \"battles/small-2.json\", \"battles/small-3.json\"]");
        folder.Replace("battles.json", "\"badger\": \"battles/burrow.json\"", "\"badger\": \"battles/small-3.json\"");

        folder.Replace("pieces.json", "\"name\": \"Rat\", \"size\": 1, \"hearts\": 2", "\"name\": \"Rat\", \"size\": 1, \"hearts\": 1");
        return folder;
    }

    private static HeadlessGame<TurnedEarthGame> Start(GameData? data, PlayerFiles playerFiles)
    {
        return HeadlessGame.Start(start => new TurnedEarthGame(start), data: data, playerFiles: playerFiles);
    }

    /// <summary>Presses the button until everybody has had their say.</summary>
    private static void ReadWhatIsSaid(HeadlessGame<TurnedEarthGame> game)
    {
        Assert.Equal(GameScreen.Talking, game.Game.Flow.Screen);

        for (int press = 0; press < 200 && game.Game.Flow.Screen == GameScreen.Talking; press++)
        {
            game.Play("wait 30 steps\npress choose");
        }

        Assert.NotEqual(GameScreen.Talking, game.Game.Flow.Screen);
    }

    private static void SkipWhatIsSaid(HeadlessGame<TurnedEarthGame> game)
    {
        Assert.Equal(GameScreen.Talking, game.Game.Flow.Screen);
        game.Play("press back\nwait 1 step");
    }

    private static void WinWithOneBlow(HeadlessGame<TurnedEarthGame> game)
    {
        game.Play("wait 2 steps");
        TurnedEarthGameTests.Click(game, new GridPlace(0, 0));
        TurnedEarthGameTests.Click(game, new GridPlace(1, 0));
        TurnedEarthGameTests.Click(game, new GridPlace(1, 0));
        game.Play("wait 200 steps");
    }

    private static void WaitForTheVillagers(HeadlessGame<TurnedEarthGame> game)
    {
        for (int step = 0; step < 3000; step++)
        {
            Battle battle = game.Game.Desk.Commander.Battle;

            if (battle.Turn == Side.Villagers && battle.Round > 1 && !game.Game.Desk.IsWatching)
            {
                break;
            }

            game.Play("wait 1 step");
        }

        game.Play("wait 1 step");
    }
}
