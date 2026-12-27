// 261226_code
// 261226_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Music;

namespace Shvlchck.Games.DeepSett.Playback;

/// <summary>Plays the song of the place where the hero is, and changes it to fit the game. It never changes the game.</summary>
internal sealed class MusicPlayer
{
    private const int Seed = 1;

    private readonly MusicFile file;
    private readonly SoundMixer mixer;

    /// <summary>All songs by their place. Places with the same song share it.</summary>
    private readonly Dictionary<string, PlayedSong> songs;

    /// <summary>Its own, because the numbers of the game must stay the same with and without music.</summary>
    private readonly RandomNumbers random = new(Seed);

    private PlayedSong? current;

    /// <summary>What happened since the last <see cref="Step"/>, or null.</summary>
    private MusicMoment? newMoment;

    /// <summary>Reads all songs. Nothing is heard before the first <see cref="Step"/>.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="file">The songs, and what belongs to what.</param>
    /// <param name="mixer">What plays them.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when a song is missing or damaged, or has no state with one of the names.
    /// </exception>
    public MusicPlayer(GameData data, MusicFile file, SoundMixer mixer)
    {
        this.file = file;
        this.mixer = mixer;
        Dictionary<string, PlayedSong> songsByFile = file.Songs.Values.Distinct().ToDictionary(name => name, name => Load(data, name, file.States));
        songs = file.Songs.ToDictionary(entry => entry.Key, entry => songsByFile[entry.Value]);
    }

    /// <summary>Gets the file of the song that plays, or null before the first step.</summary>
    public string? SongFile => current?.Player.Name;

    /// <summary>Gets the state that a song was asked for in the last step, or null when it was not asked.</summary>
    public string? RequestedState { get; private set; }

    /// <summary>Gets the short tune that the song was asked for in the last step, or null.</summary>
    public SongStinger? RequestedStinger { get; private set; }

    /// <summary>Gives the state of the songs that fits.</summary>
    public static string FindState(MusicStates states, MusicMood mood)
    {
        return mood switch
        {
            MusicMood.Calm => states.Calm,
            MusicMood.Fight => states.Fight,
            MusicMood.Badger => states.Badger,
            _ => throw new ArgumentOutOfRangeException(nameof(mood), mood, "It has no state."),
        };
    }

    /// <summary>Gives the short tune for something that happened, or null for none.</summary>
    public static SongStinger? FindStinger(MusicStingers stingers, MusicMoment moment)
    {
        return moment switch
        {
            MusicMoment.Hit => stingers.Hit,
            MusicMoment.Item => stingers.Item,
            MusicMoment.Rest => stingers.Rest,
            MusicMoment.BadgerAppears => stingers.BadgerAppears,
            MusicMoment.BadgerBeaten => stingers.BadgerBeaten,
            MusicMoment.Beaten => stingers.Beaten,
            MusicMoment.QuestFinished => stingers.QuestFinished,
            _ => throw new ArgumentOutOfRangeException(nameof(moment), moment, "Say which tune it has."),
        };
    }

    /// <summary>Says whether the song that plays is the one of a place.</summary>
    public bool PlaysSongOf(string place)
    {
        return current == songs[place];
    }

    /// <summary>Remembers that something happened. The next <see cref="Step"/> asks the song for its short tune.</summary>
    public void Add(MusicMoment moment)
    {
        if (FindStinger(file.Stingers, moment) is not null && (newMoment is null || moment > newMoment))
        {
            newMoment = moment;
        }
    }

    /// <summary>Remembers what happened in the last step of a fight.</summary>
    public void AddEvents(FightEvents events)
    {
        for (int index = 0; index < events.Current.Count; index++)
        {
            if (FindMoment(events.Current[index].Kind) is MusicMoment moment)
            {
                Add(moment);
            }
        }
    }

    /// <summary>Goes on by one step. A song is asked for a state only when it needs another one.</summary>
    /// <param name="place">Where the hero is, such as <c>forest</c>.</param>
    /// <param name="mood">What the music should fit to.</param>
    /// <param name="isBehindMenu">Whether the music is quieter, because the player reads a menu.</param>
    public void Step(string place, MusicMood mood, bool isBehindMenu)
    {
        RequestedState = null;
        RequestedStinger = null;
        PlayedSong song = songs[place];
        float fadeSeconds = current is null ? 0f : file.FadeSeconds;

        if (current is not null && current != song)
        {
            // When she comes back, this song must not begin in the middle of a fight that is long over.
            current.AskFor(file.States.Calm);
        }

        current = song;
        mixer.PlayMusic(song.Player, isBehindMenu ? file.MenuVolume : file.Volume, fadeSeconds);
        string state = FindState(file.States, mood);

        if (song.AskFor(state))
        {
            RequestedState = state;
        }

        if (newMoment is MusicMoment moment)
        {
            PlayStinger(song.Player, moment);
            newMoment = null;
        }
    }

    public void ReportState(GameState state)
    {
        SongPlayer? player = current?.Player;
        state.Add("song", SongFile);
        state.Add("state", player?.State);
        state.Add("nextState", player?.NextState);
        state.Add("stinger", player?.Stinger?.ToString());
        state.Add("nextStinger", player?.NextStinger?.ToString());
    }

    private static MusicMoment? FindMoment(FightEventKind kind)
    {
        return kind switch
        {
            FightEventKind.HeroHurt => MusicMoment.Hit,
            FightEventKind.HeroBeaten => MusicMoment.Beaten,
            FightEventKind.Rested => MusicMoment.Rest,
            FightEventKind.BadgerNoticed => MusicMoment.BadgerAppears,
            FightEventKind.BadgerDefeated => MusicMoment.BadgerBeaten,
            _ => null,
        };
    }

    private static PlayedSong Load(GameData data, string name, MusicStates states)
    {
        Song song = Song.Load(data, name);

        // Without this, a wrong name would be an error only when the state is needed for the first time.
        foreach (MusicMood mood in Enum.GetValues<MusicMood>())
        {
            string state = FindState(states, mood);

            if (!song.StateNames.Contains(state))
            {
                throw DataMistake.In(
                    MusicFile.FileName, $"The song {name} has no state '{state}'. It has {string.Join(", ", song.StateNames)}.");
            }
        }

        return new PlayedSong(song, states.Calm);
    }

    private void PlayStinger(SongPlayer player, MusicMoment moment)
    {
        if (FindStinger(file.Stingers, moment) is SongStinger stinger)
        {
            RequestedStinger = stinger;
            player.PlayStinger(stinger, random);
        }
    }

    /// <summary>One song, which keeps its place while another one plays.</summary>
    /// <param name="song">The song.</param>
    /// <param name="firstState">The state in which it begins.</param>
    private sealed class PlayedSong(Song song, string firstState)
    {
        private string askedState = firstState;

        public SongPlayer Player { get; } = new(song, firstState);

        /// <summary>Asks the song for a state, unless that is the one it was asked for last.</summary>
        /// <returns>Whether it was asked.</returns>
        public bool AskFor(string state)
        {
            if (state == askedState)
            {
                return false;
            }

            askedState = state;
            Player.SetState(state);
            return true;
        }
    }
}
