// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spadework;
using Shvlchck.Games.Spadework.Playback;
using Shvlchck.Music;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spadework.Tests.Playback;

/// <summary>What the game asks the song for. Nothing is heard.</summary>
public sealed class MusicTests : IDisposable
{
    private const string SongFile = "songs/spadework.song";

    /// <summary>
    /// Running to the right is enough here: past the golden egg and the checkpoint, below a beetle that cannot get out, over two
    /// spikes and to the exit.
    /// </summary>
    private const string Room = """
        {
          "formatVersion": 1,
          "name": "Test room",
          "map": {
            "legend": {
              ".": { "shape": "empty" },
              "#": { "shape": "solid" },
              "S": { "shape": "empty", "mark": "start" },
              "O": { "shape": "empty", "mark": "golden-egg" },
              "C": { "shape": "empty", "mark": "checkpoint" },
              "B": { "shape": "empty", "mark": "beetle" },
              "^": { "shape": "empty", "mark": "spikes" },
              "E": { "shape": "empty", "mark": "exit" }
            },
            "rows": [
              "..................................................",
              ".................#B#..............................",
              ".................###..............................",
              "..................................................",
              "..................................................",
              ".S...O....C...................^.........^.......E.",
              "##################################################"
            ]
          }
        }
        """;

    private const string RunToTheExit = "hold move-right for 600 steps";

    private readonly TemporaryDataFolder files = new();

    public MusicTests()
    {
        File.WriteAllText(files.GetPath("levels/test-room.json"), Room);
        files.ChangeJson("moods.json", moods =>
        {
            moods["enemyNear"]!["tilesToEachSide"] = 4;
            moods["enemyNear"]!["tilesUpAndDown"] = 4;
        });
        files.ChangeJson("music.json", music => music["moods"]!.AsArray().Single(mood => (string?)mood!["name"] == "enemyNear")!["lastsOnSeconds"] = 0.5);
    }

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void ARecordedGameAsksForTheStatesAndTunesOfWhatHappens()
    {
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();

        List<string> requests = PlayAndListen(game, RunToTheExit);

        Assert.True(game.Game.Room.IsFinished);
        Assert.Equal(
            [
                "goldenEgg", "checkpoint", "combat", "exploration", "hurt", "low health", "hurt", "finished", "levelFinished",
            ],
            requests);
    }

    [Fact]
    public void TheLastHitHasItsOwnTuneAndTheMusicIsCalmAgain()
    {
        // The spikes go on until nothing is left.
        files.Change("levels/test-room.json", "^.........^.......E", "^^^^^^^^^^^^^^^^^^E");
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();
        List<string> requests = [];

        while (game.Game.Room.BeatenCount == 0 && game.StepCount < 2000)
        {
            requests.AddRange(PlayAndListen(game, "hold move-right for 1 step"));
        }

        Assert.Equal(["low health", "hurt", "exploration", "beaten"], requests.TakeLast(4));
    }

    [Fact]
    public void ATuneThatIsLeftOutIsNotAskedFor()
    {
        files.ChangeJson("music.json", music =>
            music["tunes"]!.AsArray().Single(tune => (string?)tune!["name"] == "goldenEgg")!.AsObject().Remove("tune"));
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();

        List<string> requests = PlayAndListen(game, RunToTheExit);

        Assert.True(game.Game.Room.Collectables.HasGoldenEgg);
        Assert.Equal("checkpoint", requests[0]);
    }

    /// <summary>The rules never depend on the music.</summary>
    [Fact]
    public void WithoutMusicTheGameGoesTheSameWay()
    {
        List<Vector2> withMusic = PlayAndWatch();
        files.ChangeJson("music.json", music =>
        {
            music["volume"] = 0;
            music["menuVolume"] = 0;
        });
        files.ChangeJson("moods.json", moods =>
        {
            moods["enemyNear"]!["tilesToEachSide"] = 0;
            moods["nearlyBeatenHitsLeft"] = 0;
        });

        Assert.Equal(withMusic, PlayAndWatch());

        List<Vector2> PlayAndWatch()
        {
            using HeadlessGame<SpadeworkGame> game = StartInTheRoom();
            List<Vector2> places = [];
            game.Play(RunToTheExit, afterStep: () => places.Add(game.Game.Room.Character.Feet));
            return places;
        }
    }

    [Fact]
    public void TheSongStartsAtTheTitleAndGoesOnThroughTheScreens()
    {
        using HeadlessGame<SpadeworkGame> game = Start();
        game.Play("wait 1 step");
        PlayedSound song = Assert.Single(game.PlayedSounds);
        Assert.Equal((SongFile, 0.5f), (song.File, song.Volume));

        game.EnterFirstLevel();
        game.Play("wait 60 steps\npress pause\nwait 60 steps\npress pause");

        Assert.Single(game.PlayedSounds, sound => sound.File == SongFile);
        Assert.Contains("\"mood\": \"calm\"", game.GetState().ToJson(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InALevelTheMusicIsLouderThanBehindAMenu()
    {
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();

        // Only the start of music is written down, and new data starts it again.
        game.Play("press read-data-again");

        Assert.Equal([0.5f, 0.8f], game.PlayedSounds.Where(sound => sound.File == SongFile).Select(sound => sound.Volume));
    }

    [Fact]
    public void ThePauseAsksForNothing()
    {
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();
        game.Play("hold move-right for 20 steps");

        while (game.Game.Music.RequestedTune is null && game.StepCount < 600)
        {
            game.Play("hold move-right for 1 step");
        }

        Assert.Equal("goldenEgg", game.Game.Music.RequestedTune);
        Assert.Empty(PlayAndListen(game, "press pause\nwait 200 steps"));
    }

    [Fact]
    public void LeavingADangerousLevelMakesTheMusicCalm()
    {
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();

        while (game.Game.Music.Mood != MusicFollower.NearlyBeaten && game.StepCount < 2000)
        {
            game.Play("hold move-right for 1 step");
        }

        Assert.Empty(PlayAndListen(game, "press pause\npress menu-up"));
        Assert.Equal("Title screen", game.Game.Flow.Menu!.SelectedItem.Text);
        Assert.Equal(["exploration"], PlayAndListen(game, "press menu-select\nwait 10 steps"));
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    [Fact]
    public void AfterALevelTheSongEndsAndANewLevelStartsItAgain()
    {
        using HeadlessGame<SpadeworkGame> game = StartInTheRoom();
        game.Play(RunToTheExit);
        Assert.Equal((GameScreen.Results, "finished"), (game.Game.Flow.Screen, GetMusicValue(game, "state")));

        game.Play("wait 1200 steps");
        Assert.Contains("\"hasEnded\": true", game.GetState().ToJson());

        Assert.Equal(["exploration"], PlayAndListen(game, "press menu-down\nhold menu-select for 1 step\nwait 2 steps"));
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Contains("\"hasEnded\": false", game.GetState().ToJson());
        Assert.Equal(("exploration", "intro"), (GetMusicValue(game, "state"), GetMusicValue(game, "section")));
    }

    [Fact]
    public void TheSettingsChangeOnlyTheMusic()
    {
        using HeadlessGame<SpadeworkGame> game = Start();
        game.Play("press menu-down\npress menu-select");
        Assert.Equal("Music", game.Game.Flow.Menu!.SelectedItem.Text);
        int effectsVolume = game.Game.Flow.Settings.Current.EffectsVolume;
        int musicVolume = game.Game.Flow.Settings.Current.MusicVolume;

        game.Play("press menu-left");

        Assert.Equal(
            (musicVolume - 10, effectsVolume),
            (game.Game.Flow.Settings.Current.MusicVolume, game.Game.Flow.Settings.Current.EffectsVolume));
    }

    /// <summary>Through the room with a pause, back to it from the results, hurt until the last hit, and to the title.</summary>
    [Fact]
    public void TheMusicChangesInTheSameStepsAsEver()
    {
        using HeadlessGame<SpadeworkGame> game = Start();
        MusicRecording recording = new(() => (game.Game.Music.Player, game.Game.Music.Volume));

        Play("wait 30 steps\nhold menu-select for 1 step\nwait 1 step\nhold menu-select for 1 step\nhold move-right for 60 steps");
        Play("press pause\nwait 100 steps\npress pause");
        Play(RunToTheExit);
        Play("wait 900 steps\npress menu-down\nhold menu-select for 1 step\nwait 2 steps");
        Play("hold move-right for 330 steps\npress pause\npress menu-up\npress menu-select\nwait 200 steps");

        recording.AssertIsAsSaved("Shvlchck.Spadework.Tests", "test-room");

        void Play(string script)
        {
            game.Play(script, () => recording.Listen(game.StepCount));
        }
    }

    [Fact]
    public void TheMusicOfTheRecordedTourIsTheSameAsEver()
    {
        using GameData data = GameData.OpenFolder(TestData.Folder);
        using HeadlessGame<SpadeworkGame> game = HeadlessGame.Start(start => new SpadeworkGame(start), data: data);
        MusicRecording recording = new(() => (game.Game.Music.Player, game.Game.Music.Volume));
        game.EnterFirstLevel();

        game.Play(File.ReadAllText(Path.Combine(TestData.Recordings, "tour.txt")), () => recording.Listen(game.StepCount));

        recording.AssertIsAsSaved("Shvlchck.Spadework.Tests", "tour");
    }

    /// <summary>Plays, and gives each state and short tune that the song was asked for, in their order.</summary>
    private static List<string> PlayAndListen(HeadlessGame<SpadeworkGame> game, string script)
    {
        List<string> requests = [];
        game.Play(script, afterStep: () =>
        {
            if (game.Game.Music.RequestedState is string state)
            {
                requests.Add(state);
            }

            if (game.Game.Music.RequestedTune is string tune)
            {
                requests.Add(tune);
            }
        });
        return requests;
    }

    private static string GetMusicValue(HeadlessGame<SpadeworkGame> game, string name)
    {
        using JsonDocument state = JsonDocument.Parse(game.GetState().ToJson());
        return state.RootElement.GetProperty("music").GetProperty(name).GetString()!.ToLowerInvariant();
    }

    private HeadlessGame<SpadeworkGame> Start()
    {
        return HeadlessGame.Start(start => new SpadeworkGame(start), data: files.Data);
    }

    private HeadlessGame<SpadeworkGame> StartInTheRoom()
    {
        HeadlessGame<SpadeworkGame> game = Start();
        game.EnterFirstLevel();
        return game;
    }
}
