// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Roadworks.Tests.Racing;
using Shvlchck.Roadworks.Tests.Tracks;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests.Playback;

/// <summary>Plays the game without a window, and looks at what it asks of its song.</summary>
public sealed class MusicTests : IDisposable
{
    private readonly TemporaryGameFolder folder = new();
    private GameData? data;
    private HeadlessGame<RoadworksGame>? game;

    public void Dispose()
    {
        game?.Dispose();
        data?.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheMenusHaveTheirStateAndVolume()
    {
        HeadlessGame<RoadworksGame> play = Start();
        play.Play("wait 30 steps");

        Assert.Equal("menus", play.Game.Music.Place);
        Assert.Equal(0.7f, play.Game.Music.Volume);
        Assert.Single(play.PlayedSounds, sound => sound.IsMusic);
    }

    [Fact]
    public void ADriveHasItsStateAndPausingMakesItQuieter()
    {
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);
        play.Play("wait 30 steps");

        Assert.Equal(("track", "race"), (play.Game.Music.Place, play.Game.Music.Mood));
        Assert.Equal(0.5f, play.Game.Music.Volume);

        play.Play("press pause\nwait 5 steps");
        Assert.Equal(("track", "race"), (play.Game.Music.Place, play.Game.Music.Mood));
        Assert.Equal(0.35f, play.Game.Music.Volume);

        play.Play(MenuScripts.GoToTitle.Replace("press pause\n", string.Empty, StringComparison.Ordinal) + "\nwait 5 steps");
        Assert.Equal("menus", play.Game.Music.Place);
        Assert.Equal(0.7f, play.Game.Music.Volume);
    }

    /// <summary>A race of one lap is in its last lap from the start line on.</summary>
    [Fact]
    public void TheLastLapAndTheFinishAreHeardInTheSong()
    {
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);
        Assert.False(play.Game.Music.IsEnding);

        List<string> moods = FinishRace(play);

        Assert.Equal(["race", "lastLap"], moods.Distinct());
        Assert.Equal(play.Game.Flow.Result.Place == 1 ? "win" : "finish", play.Game.Music.RequestedTune);
        Assert.True(play.Game.Music.IsEnding);

        // The next drive begins the song again.
        play.Play("wait 90 steps\npress menu-down\npress menu-down\npress menu-select\nwait 5 steps");
        Assert.Equal(GameScreen.Title, play.Game.Flow.Screen);
        Assert.False(play.Game.Music.IsEnding);
        Assert.Equal("menus", play.Game.Music.Place);
    }

    [Fact]
    public void WithoutMusicTheSoundSaysThatTheRaceIsOver()
    {
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        folder.Replace("settings.json", "\"musicVolume\": 60", "\"musicVolume\": 0");
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);

        FinishRace(play);

        Assert.Null(play.Game.Music.RequestedTune);
        SoundsFile sounds = TestFiles.Game.Sounds;
        string expected = play.Game.Flow.Result.Place == 1 ? sounds.Events.Win.File : sounds.Events.Finish.File;
        Assert.Single(play.PlayedSounds, sound => sound.File == expected);
    }

    [Fact]
    public void ABestLapHasItsTuneInPlaceOfItsSound()
    {
        HeadlessGame<RoadworksGame> play = Start();
        play.Play(MenuScripts.OpenTimeTrialTracks + "\nhold menu-select for 1 step\nwait 1 step");
        AutoDriver driver = new((Track)play.Game.Drive.Place, play.Game.Drive.Car);

        for (int step = 0; step < 60 * 150 && play.Game.Drive.Laps!.LapNumber < 2; step++)
        {
            play.Play(AutoDriver.WriteScript(driver.Decide()));
        }

        Assert.Equal("bestLap", play.Game.Music.RequestedTune);
        Assert.DoesNotContain(play.PlayedSounds, sound => sound.File == TestFiles.Game.Sounds.Events.BestLap.File);
    }

    [Fact]
    public void AStateThatTheSongDoesNotHaveIsReported()
    {
        folder.Replace("music.json", "\"last lap\"", "\"no such state\"");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Start());

        Assert.Contains("no such state", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>A race of one lap from the title to the title, and two laps against the clock with a pause.</summary>
    [Theory]
    [InlineData("race")]
    [InlineData("time-trial")]
    public void TheMusicChangesInTheSameStepsAsEver(string name)
    {
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        HeadlessGame<RoadworksGame> play = Start();
        MusicRecording recording = new(() => (play.Game.Music.Player, play.Game.Music.Volume));
        bool isRace = name == "race";
        Play("wait 30 steps\n" + (isRace ? MenuScripts.OpenRaceTracks : MenuScripts.OpenTimeTrialTracks) + "\nhold menu-select for 1 step\nwait 1 step");
        AutoDriver driver = new((Track)play.Game.Drive.Place, play.Game.Drive.Car);

        for (int step = 0; step < 60 * 150 && play.Game.Flow.Screen == GameScreen.Driving && (isRace || play.Game.Drive.Laps!.LapNumber < 2); step++)
        {
            Play(AutoDriver.WriteScript(driver.Decide()));
        }

        Play(isRace
            ? "wait 1500 steps\npress menu-down\npress menu-down\npress menu-select\nwait 200 steps"
            : "press pause\nwait 100 steps\npress pause\nwait 200 steps\n" + MenuScripts.GoToTitle + "\nwait 200 steps");

        recording.AssertIsAsSaved("Shvlchck.Roadworks.Tests", name);

        void Play(string script)
        {
            play.Play(script, () => recording.Listen(play.StepCount));
        }
    }

    private static List<string> FinishRace(HeadlessGame<RoadworksGame> play)
    {
        AutoDriver driver = new((Track)play.Game.Drive.Place, play.Game.Drive.Car);
        List<string> moods = [];

        for (int step = 0; step < 60 * 120 && play.Game.Flow.Screen == GameScreen.Driving; step++)
        {
            play.Play(AutoDriver.WriteScript(driver.Decide()));
            moods.Add(play.Game.Music.Mood);
        }

        Assert.Equal(GameScreen.Results, play.Game.Flow.Screen);
        return moods;
    }

    private HeadlessGame<RoadworksGame> Start()
    {
        data = GameData.OpenFolder(folder.Path);
        game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        return game;
    }
}
