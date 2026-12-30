// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Audio;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Music.Following;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Music.Tests;

/// <summary>Music that follows a game: moods, places, short tunes, volumes, and the end of a song.</summary>
public sealed class GameMusicTests : IDisposable
{
    private const int StepsPerSecond = 10;
    private const int StepsUntilNextBar = 40;

    /// <summary>A game with two songs, three moods with all their times, and three tunes.</summary>
    private const string TwoSongs = """
        {
          "formatVersion": 1,
          "song": "songs/forest.song",
          "volume": 0.8,
          "menuVolume": 0.5,
          "pauseVolume": 0.25,
          "fadeSeconds": 1,
          "moods": [
            { "name": "boss", "state": "boss" },
            { "name": "fight", "state": "combat", "lastsOnSeconds": 0.3, "shortestSeconds": 0.6, "beginsAfterSeconds": 0.2 },
            { "name": "calm", "state": "exploration" }
          ],
          "places": {
            "forest": {},
            "menus": { "state": "paused" },
            "cave": { "song": "songs/cave.song" },
            "lake": { "states": { "calm": "safe" } }
          },
          "tunes": [
            { "name": "questFinished", "tune": "questComplete" },
            { "name": "item", "tune": "itemGet" },
            { "name": "step" }
          ]
        }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly SoundMixer mixer = new();
    private GameData? data;

    public void Dispose()
    {
        data?.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((GameMusicFile.Format.CreateSchema(), "schemas/music.schema.json"));
    }

    [Fact]
    public void TheMostImportantMoodThatIsTrueIsHeard()
    {
        GameMusic music = Load(TwoSongs);
        music.Step("forest");
        Assert.Equal("calm", music.Mood);
        Assert.Null(music.RequestedState);

        music.SetMood("fight", true);
        music.SetMood("boss", true);
        music.Step("forest");

        Assert.Equal("boss", music.Mood);
        Assert.Equal("boss", music.RequestedState);
        music.Step("forest");
        Assert.Null(music.RequestedState);
    }

    [Fact]
    public void AMoodBeginsLaterAndLastsOnAsLongAsTheFileSays()
    {
        GameMusic music = Load(TwoSongs);
        Assert.Equal("ccccc", Follow(music, "f.f.."));

        // It begins with the second step in a row, and then lasts three steps longer than the last one that was true.
        Assert.Equal("cffffffffccc", Follow(music, "ffffff......"));
        Assert.Equal("cffffffffffc", Follow(music, "ffff..ff...."));
    }

    [Fact]
    public void AShortMoodIsStillHeardForItsShortestTime()
    {
        GameMusic music = Load(TwoSongs);
        Assert.Equal("cffffffc", Follow(music, "ff......"));
    }

    [Fact]
    public void OnlyAMoreImportantMoodEndsAnotherOneBeforeItsShortestTime()
    {
        GameMusic music = Load(TwoSongs);
        Assert.Equal("cfbbffffffcc", Follow(music, "ffBBff......"));
    }

    [Fact]
    public void MoodsThatChangeInEveryStepNeverMakeTheMusicNervous()
    {
        GameMusic music = Load(TwoSongs.Replace("\"beginsAfterSeconds\": 0.2", "\"beginsAfterSeconds\": 0", StringComparison.Ordinal));
        string heard = Follow(music, string.Concat(Enumerable.Repeat("f.", 100)));
        Assert.Equal(new string('f', 200), heard);

        music.CalmDown();
        RandomNumbers random = new(5);
        string wild = string.Concat(Enumerable.Range(0, 3000).Select(_ => random.NextBool(0.1f) ? 'f' : '.'));
        string[] fights = Follow(music, wild).Split('c', StringSplitOptions.RemoveEmptyEntries);
        Assert.True(fights.Length > 20);
        Assert.All(fights.SkipLast(1), fight => Assert.True(fight.Length >= 6, $"A fight was heard for only {fight.Length} steps."));
    }

    [Fact]
    public void WhileTheGameStandsStillNoTimeGoesBy()
    {
        GameMusic music = Load(TwoSongs);
        Follow(music, "ffffffff");
        music.SetMood("fight", false);

        for (int step = 0; step < 50; step++)
        {
            music.Step("forest", MusicScreen.Pause, isGoingOn: false);
        }

        Assert.Equal("fight", music.Mood);
        Assert.Equal("fffc", Follow(music, "...."));
    }

    [Fact]
    public void CalmingDownForgetsWhatWasTrue()
    {
        GameMusic music = Load(TwoSongs);
        Follow(music, "ffff");
        music.CalmDown();
        Assert.Equal("calm", music.Mood);
        music.Step("forest");
        Assert.Equal("calm", music.Mood);
        Assert.Equal("exploration", music.RequestedState);
    }

    [Fact]
    public void PlacesHaveStatesOfTheirOwn()
    {
        GameMusic music = Load(TwoSongs);
        music.Step("menus");
        Assert.Equal("paused", music.RequestedState);
        music.Step("lake");
        Assert.Equal("safe", music.RequestedState);
        music.SetMood("boss", true);
        music.Step("lake");
        Assert.Equal("boss", music.RequestedState);

        // The menu has one state for everything, and the mood is still there after it.
        music.Step("menus", isGoingOn: false);
        Assert.Equal("paused", music.RequestedState);
        music.Step("forest", isGoingOn: false);
        Assert.Equal("boss", music.RequestedState);
        Assert.Equal("songs/forest.song", music.Player!.Name);
    }

    [Fact]
    public void ASongThatIsLeftGoesBackToItsCalmState()
    {
        GameMusic music = Load(TwoSongs);
        Follow(music, "ffff");
        SongPlayer forest = music.Player!;
        Listen();
        Assert.Equal("combat", forest.State);

        music.SetMood("fight", false);
        music.Step("cave");
        Assert.Equal("songs/cave.song", music.Player!.Name);
        Assert.Equal("calm", music.Mood);
        Assert.Equal("exploration", forest.NextState);

        music.Step("forest");
        Assert.Same(forest, music.Player);
        Assert.Null(music.RequestedState);
        Listen();
        Assert.Equal("exploration", forest.State);
    }

    [Fact]
    public void OfTwoTunesTheMoreImportantOneIsHeard()
    {
        GameMusic music = Load(TwoSongs);
        Assert.True(music.Play("item"));
        Assert.True(music.Play("questFinished"));
        Assert.True(music.Play("item"));
        music.Step("forest");
        Assert.Equal("questFinished", music.RequestedTune);
        Assert.Equal(SongStinger.QuestComplete, music.Player!.NextStinger);
        Assert.True(music.IsTunePlaying);

        music.Step("forest");
        Assert.Null(music.RequestedTune);
    }

    [Fact]
    public void TheGameHearsWhetherASoundHasToSayIt()
    {
        GameMusic music = Load(TwoSongs);
        Assert.False(music.Play("step"));
        Assert.True(music.Play("item"));
        music.Step("forest");

        mixer.MusicVolume = 0f;
        Assert.False(music.Play("questFinished"));
        music.Step("forest");
        Assert.Null(music.RequestedTune);
    }

    [Fact]
    public void ASongEndsAndBeginsAgain()
    {
        GameMusic music = Load(TwoSongs);
        music.BeginAgain();
        music.Step("forest");
        Assert.False(music.IsEnding);

        music.End();
        Assert.True(music.IsEnding);
        Assert.Equal(SongSection.Outro, music.Player!.NextSection);
        music.BeginAgain();
        Assert.False(music.IsEnding);
        Assert.Equal(SongSection.Intro, music.Player.NextSection);
    }

    [Fact]
    public void TheOutroCanWaitForTheTune()
    {
        GameMusic music = Load(TwoSongs);
        music.Step("forest");
        music.Play("questFinished");
        music.End(waitsForTune: true);
        music.Step("forest");
        Assert.False(music.IsEnding);
        int steps = 0;

        while (music.IsTunePlaying)
        {
            Listen(steps: 1);
            Assert.False(music.IsEnding);
            steps++;
        }

        music.Step("forest");
        Assert.True(music.IsEnding);
        Assert.InRange(steps, 5, 200);
    }

    [Fact]
    public void ASongThatHasEndedBeginsAgainWhenThePlayerComesBack()
    {
        GameMusic music = Load(TwoSongs);
        music.Step("forest");
        music.End();
        music.Step("cave");
        Assert.False(music.IsEnding);
        music.Step("forest");
        Assert.False(music.IsEnding);
        Assert.Equal(SongSection.Intro, music.Player!.NextSection);
    }

    [Fact]
    public void EachScreenHasItsVolume()
    {
        GameMusic music = Load(TwoSongs);
        Assert.Equal([0.8f, 0.5f, 0.25f], FindVolumes(music));

        GameMusic plain = Load(Plain);
        Assert.Equal([0.8f, 0.8f, 0.8f], FindVolumes(plain));

        static float[] FindVolumes(GameMusic music)
        {
            return [.. Enum.GetValues<MusicScreen>().Select(screen =>
            {
                music.Step(screen: screen);
                return music.Volume;
            })];
        }
    }

    [Fact]
    public void TheReportSaysWhatWasAskedFor()
    {
        GameMusic music = Load(TwoSongs);
        music.SetMood("boss", true);
        music.Play("item");
        music.Step("forest");
        GameState state = new();
        music.ReportState(state);
        JsonNode report = JsonNode.Parse(state.ToJson())!;
        Assert.Equal("boss", (string?)report["mood"]);
        Assert.Equal("forest", (string?)report["place"]);
        Assert.Equal("boss", (string?)report["askedState"]);
        Assert.Equal("exploration", (string?)report["state"]);
        Assert.Equal("item", (string?)report["askedTune"]);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        GameMusic music = Load(TwoSongs);
        Run(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Run(1000);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        void Run(int steps)
        {
            for (int step = 0; step < steps; step++)
            {
                music.SetMood("fight", step % 40 < 20);
                music.SetMood("boss", step % 90 == 0);

                if (step % 30 == 0)
                {
                    music.Play("item");
                }

                music.Step(step % 200 < 100 ? "forest" : "cave", step % 7 == 0 ? MusicScreen.Pause : MusicScreen.Playing);
            }
        }
    }

    [Fact]
    public void NamesThatDoNotExistAreRefusedWithTheRightOnes()
    {
        GameMusic music = Load(TwoSongs);
        Assert.Contains("'figth'. Did you mean 'fight'?", Assert.Throws<ArgumentException>(() => music.SetMood("figth", true)).Message, StringComparison.Ordinal);
        Assert.Contains("'itm'. Did you mean 'item'?", Assert.Throws<ArgumentException>(() => music.Play("itm")).Message, StringComparison.Ordinal);
        Assert.Contains("'cav'. Did you mean 'cave'?", Assert.Throws<ArgumentException>(() => music.Step("cav")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MistakesInTheFileAreFoundAtTheStartWithTheirPlaces()
    {
        string message = Fail(
            """
            {
              "formatVersion": 1,
              "volume": 1,
              "moods": [
                { "name": "fight", "state": "combat" },
                { "name": "fight", "state": "exploration" }
              ],
              "places": {
                "cave": { },
                "lake": { "song": "songs/cave.song", "state": "safe", "states": { "fihgt": "boss" } }
              },
              "tunes": [ { "name": "item" }, { "name": "item" } ]
            }
            """,
            new GameMusicNames { Moods = ["boss"], Places = ["lake", "forest"], Tunes = ["won"] });

        Assert.StartsWith("SHV7007", message, StringComparison.Ordinal);
        AssertContainsAll(
            message,
            "music.json, line 6, column 15: The mood 'fight' is there twice.",
            "line 12, column 44: The tune 'item' is there twice.",
            "line 9, column 13: The place 'cave' has no song.",
            "line 10, column 69: With 'state', one state is heard for all moods.",
            "line 10, column 69: There is no mood 'fihgt'. Did you mean 'fight'?",
            "line 4, column 12: The game uses the mood 'boss', which is not in 'moods'.",
            "line 8, column 13: The game uses the place 'forest'",
            "line 4, column 12: The game has no mood 'fight'. Remove it, or correct its name. The game uses 'boss'.",
            "line 12, column 12: The game uses the tune 'won'");
    }

    [Fact]
    public void StatesThatASongDoesNotHaveAreFoundAtTheStart()
    {
        string message = Fail(
            """
            {
              "formatVersion": 1,
              "song": "songs/forest.song",
              "volume": 1,
              "moods": [ { "name": "fight", "state": "combt" }, { "name": "calm", "state": "exploration" } ],
              "places": {
                "cave": { "song": "songs/cave.song" },
                "menus": { "state": "menu" },
                "lake": { "states": { "calm": "lakeside" } }
              }
            }
            """);
        AssertContainsAll(
            message,
            "music.json, line 5, column 42: The song songs/forest.song has no state 'combt'. Did you mean 'combat'?",
            "line 5, column 42: The song songs/cave.song has no state 'combt'.",
            "line 8, column 25: The song songs/forest.song has no state 'menu'.",
            "line 9, column 35: The song songs/forest.song has no state 'lakeside'. There are 'exploration'");
    }

    [Fact]
    public void AFileWithoutASongOrMoodSaysWhatToAdd()
    {
        AssertContainsAll(
            Fail("""{ "formatVersion": 1, "volume": 1, "moods": [] }"""), "There is no song. Add 'song'", "There is no mood. Add one");
        AssertContainsAll(
            Fail("""{ "formatVersion": 1, "volume": 1, "moods": [], "places": { "a.b": {} } }"""), "line 1, column 62: The name 'a.b' cannot be used.");
    }

    private const string Plain = """
        { "formatVersion": 1, "song": "songs/forest.song", "volume": 0.8, "moods": [ { "name": "calm", "state": "exploration" } ] }
        """;

    /// <summary>Plays the steps of a text, where f is a fight, B a boss and a fight, and a point neither.</summary>
    /// <returns>The first letter of the mood that is heard after each step.</returns>
    private static string Follow(GameMusic music, string steps)
    {
        return string.Concat(steps.Select(step =>
        {
            music.SetMood("fight", step is 'f' or 'B');
            music.SetMood("boss", step == 'B');
            music.Step("forest");
            return music.Mood[0];
        }));
    }

    private static void AssertContainsAll(string message, params string[] parts)
    {
        Assert.All(parts, part => Assert.True(message.Contains(part, StringComparison.Ordinal), $"{part}\nis not in\n{message}"));
    }

    private GameMusic Load(string file, GameMusicNames? names = null)
    {
        data?.Dispose();
        Directory.CreateDirectory(folder.PathTo("songs"));
        File.WriteAllText(folder.PathTo("game.json"), """{ "formatVersion": 1, "title": "Music", "company": "Tests", "version": "1.0.0" }""");
        File.WriteAllText(folder.PathTo("music.json"), file);
        File.WriteAllBytes(folder.PathTo("songs", "forest.song"), ReferenceSongs.ReadBytes("electronic.json"));
        File.WriteAllBytes(folder.PathTo("songs", "cave.song"), ReferenceSongs.ReadBytes("chiptune.json"));
        data = GameData.OpenFolder(folder.FullPath);
        return GameMusic.Load(data, "music.json", mixer, StepsPerSecond, names);
    }

    private string Fail(string file, GameMusicNames? names = null)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Load(file, names));
        return $"{error.Code} {error.Message}";
    }

    /// <summary>Lets the song play until what waits for the next bar has happened.</summary>
    private void Listen(int steps = StepsUntilNextBar)
    {
        mixer.SkipLiveMusic(steps * SoundMixer.SamplesPerSecond / StepsPerSecond);
    }
}
