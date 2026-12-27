// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Music;
using Shvlchck.Roadworks.Tests.Racing;
using Shvlchck.Roadworks.Tests.Tracks;

namespace Shvlchck.Roadworks.Tests.Playback;

/// <summary>Plays the game without a window, and looks at what it asks of its song.</summary>
public sealed class MusicTests : IDisposable
{
    private static readonly MusicFile Music = TestFiles.Game.Music;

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

        Assert.Equal(Music.States.Menus, play.Game.Music.RequestedState);
        Assert.Equal(Music.MenuVolume, play.Game.Music.Volume);
        Assert.Single(play.PlayedSounds, sound => sound.IsMusic);
    }

    [Fact]
    public void ADriveHasItsStateAndPausingMakesItQuieter()
    {
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);
        play.Play("wait 30 steps");

        Assert.Equal(Music.States.Race, play.Game.Music.RequestedState);
        Assert.Equal(Music.Volume, play.Game.Music.Volume);

        play.Play("press pause\nwait 5 steps");
        Assert.Equal(Music.States.Race, play.Game.Music.RequestedState);
        Assert.Equal(Music.PauseVolume, play.Game.Music.Volume);

        play.Play(MenuScripts.GoToTitle.Replace("press pause\n", string.Empty, StringComparison.Ordinal) + "\nwait 5 steps");
        Assert.Equal(Music.States.Menus, play.Game.Music.RequestedState);
        Assert.Equal(Music.MenuVolume, play.Game.Music.Volume);
    }

    /// <summary>A race of one lap is in its last lap from the start line on.</summary>
    [Fact]
    public void TheLastLapAndTheFinishAreHeardInTheSong()
    {
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);
        Assert.False(play.Game.Music.IsEnding);

        List<string?> states = FinishRace(play);

        Assert.Equal([Music.States.Race, Music.States.LastLap], states.Distinct());
        SongStinger expected = play.Game.Flow.Result.Place == 1 ? Music.Stingers.Win!.Value : Music.Stingers.Finish!.Value;
        Assert.Equal(expected, play.Game.Music.RequestedStinger);
        Assert.True(play.Game.Music.IsEnding);

        // The next drive begins the song again.
        play.Play("wait 90 steps\npress menu-down\npress menu-down\npress menu-select\nwait 5 steps");
        Assert.Equal(GameScreen.Title, play.Game.Flow.Screen);
        Assert.False(play.Game.Music.IsEnding);
        Assert.Equal(Music.States.Menus, play.Game.Music.RequestedState);
    }

    [Fact]
    public void WithoutMusicTheSoundSaysThatTheRaceIsOver()
    {
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        folder.Replace("settings.json", "\"musicVolume\": 60", "\"musicVolume\": 0");
        HeadlessGame<RoadworksGame> play = Start();
        MenuScripts.GoToRace(play);

        FinishRace(play);

        Assert.Null(play.Game.Music.RequestedStinger);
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

        Assert.Equal(Music.Stingers.BestLap, play.Game.Music.RequestedStinger);
        Assert.DoesNotContain(play.PlayedSounds, sound => sound.File == TestFiles.Game.Sounds.Events.BestLap.File);
    }

    [Fact]
    public void AStateThatTheSongDoesNotHaveIsReported()
    {
        folder.Replace("music.json", "\"last lap\"", "\"no such state\"");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Start());

        Assert.Contains("no such state", mistake.Message, StringComparison.Ordinal);
    }

    private static List<string?> FinishRace(HeadlessGame<RoadworksGame> play)
    {
        AutoDriver driver = new((Track)play.Game.Drive.Place, play.Game.Drive.Car);
        List<string?> states = [];

        for (int step = 0; step < 60 * 120 && play.Game.Flow.Screen == GameScreen.Driving; step++)
        {
            play.Play(AutoDriver.WriteScript(driver.Decide()));
            states.Add(play.Game.Music.RequestedState);
        }

        Assert.Equal(GameScreen.Results, play.Game.Flow.Screen);
        return states;
    }

    private HeadlessGame<RoadworksGame> Start()
    {
        data = GameData.OpenFolder(folder.Path);
        game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        return game;
    }
}
