// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Music;

namespace Shvlchck.Games.Roadworks.Playback;

/// <summary>Something that can have a short tune of the song.</summary>
internal enum MusicMoment
{
    BestLap,
    Win,
    Finish,
}

/// <summary>Plays the song, and changes it to fit the game. It never changes the game.</summary>
internal sealed class MusicPlayer
{
    private const int Seed = 1;

    private readonly MusicFile file;
    private readonly SoundMixer mixer;
    private readonly SongPlayer player;

    /// <summary>Its own, because the numbers of the game must stay the same with and without music.</summary>
    private readonly RandomNumbers random = new(Seed);

    /// <summary>Whether the outro was asked for, so that the song must begin again for what comes next.</summary>
    private bool isEnding;

    /// <summary>Reads the song. Nothing is heard before the first <see cref="Step"/>.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="file">The song, and what belongs to what.</param>
    /// <param name="mixer">What plays it.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the song is missing or damaged, or has no state with one of the names.
    /// </exception>
    public MusicPlayer(GameData data, MusicFile file, SoundMixer mixer)
    {
        this.file = file;
        this.mixer = mixer;
        Song song = Song.Load(data, file.Song);

        // Without this, a wrong name would be an error only when the state is needed for the first time.
        foreach (string state in (string[])[file.States.Menus, file.States.Race, file.States.LastLap])
        {
            if (!song.StateNames.Contains(state))
            {
                throw DataMistake.In(
                    MusicFile.FileName, $"The song {file.Song} has no state '{state}'. It has {string.Join(", ", song.StateNames)}.");
            }
        }

        player = new SongPlayer(song, file.States.Menus);
    }

    /// <summary>Gets the state that the song was asked for in the last step, or null before the first one.</summary>
    public string? RequestedState { get; private set; }

    /// <summary>Gets the short tune that was asked for since the last new drive, or null.</summary>
    public SongStinger? RequestedStinger { get; private set; }

    /// <summary>Gets how loud the song was played in the last step, before the player's setting.</summary>
    public float Volume { get; private set; }

    /// <summary>Gets whether the outro was asked for.</summary>
    public bool IsEnding => isEnding;

    /// <summary>Begins the song with its intro, which builds up to the tune, for a drive that starts or for the title.</summary>
    public void StartAgain()
    {
        player.GoTo(SongSection.Intro);
        isEnding = false;
        RequestedStinger = null;
    }

    /// <summary>Lets the song come to its end, after the finish of a race.</summary>
    public void End()
    {
        player.End();
        isEnding = true;
    }

    /// <summary>Plays the short tune for something that happened.</summary>
    /// <param name="moment">What happened.</param>
    /// <param name="musicLoudness">How loud the player wants the music.</param>
    /// <returns>False when there is no tune or the player hears no music, so that a sound has to say it.</returns>
    public bool TryPlayStinger(MusicMoment moment, float musicLoudness)
    {
        SongStinger? stinger = moment switch
        {
            MusicMoment.BestLap => file.Stingers.BestLap,
            MusicMoment.Win => file.Stingers.Win,
            MusicMoment.Finish => file.Stingers.Finish,
            _ => throw new ArgumentOutOfRangeException(nameof(moment), moment, "Say which tune it has."),
        };

        if (stinger is not SongStinger tune || musicLoudness <= 0f)
        {
            return false;
        }

        RequestedStinger = tune;
        player.PlayStinger(tune, random);
        return true;
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="screen">What the player sees.</param>
    /// <param name="hasDrive">Whether a race or a time trial is going on.</param>
    /// <param name="race">The race, or null when the player drives alone.</param>
    public void Step(GameScreen screen, bool hasDrive, Race? race)
    {
        RequestedState = FindState(hasDrive, race);
        player.SetState(RequestedState);
        Volume = FindVolume(screen, hasDrive);
        mixer.PlayMusic(player, Volume);
    }

    public void ReportState(GameState state)
    {
        state.Add("state", player.State);
        state.Add("nextState", player.NextState);
        state.Add("section", player.Position.Section.ToString());
        state.Add("stinger", RequestedStinger?.ToString());
        state.Add("isEnding", isEnding);
    }

    private string FindState(bool hasDrive, Race? race)
    {
        if (!hasDrive)
        {
            return file.States.Menus;
        }

        bool isLastLap = race is not null && race.Player.Laps.LapNumber >= race.LapCount;
        return isLastLap ? file.States.LastLap : file.States.Race;
    }

    private float FindVolume(GameScreen screen, bool hasDrive)
    {
        if (!hasDrive)
        {
            return file.MenuVolume;
        }

        return screen is GameScreen.Driving or GameScreen.Results ? file.Volume : file.PauseVolume;
    }
}
