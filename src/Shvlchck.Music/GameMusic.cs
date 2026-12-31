// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Music.Following;

namespace Shvlchck.Music;

/// <summary>
/// Plays the music of a game and lets it follow what happens. The game says in each step what is true, where the player is and what
/// happened. <c>music.json</c> says how that sounds.
/// </summary>
/// <remarks>
/// In each step, first call <see cref="SetMood"/> for each mood, <see cref="Play(string)"/> for what happened, and then <see cref="Step"/> once,
/// also in menus. Without a mood that is true, the last one of the file is heard.<br/>
/// It never changes the game: its random numbers are its own, so a recording of a game is the same with and without music. A step makes no
/// garbage.<br/>
/// The format is <c>schemas/music.schema.json</c>. For a song that does not follow anything, a <see cref="SongPlayer"/> is enough.
/// </remarks>
public sealed class GameMusic
{
    private const int Seed = 1;

    private readonly GameMusicFile file;
    private readonly SoundMixer mixer;
    private readonly MoodChooser moods;
    private readonly PlayedSong? usualSong;

    /// <summary>The song of each place. Places with the same song share it.</summary>
    private readonly Dictionary<string, PlayedSong> songsOfPlaces;

    /// <summary>Its own, because the numbers of the game must stay the same with and without music.</summary>
    private readonly RandomNumbers random = new(Seed);

    private PlayedSong? current;
    private MusicPlaceEntry? place;

    /// <summary>The most important tune that was asked for since the last step, as its number in the file, or null.</summary>
    private int? newTune;
    private bool isEndWaiting;
    private bool hasBegun;

    private GameMusic(GameMusicFile file, IReadOnlyDictionary<string, Song> songs, SoundMixer mixer, int stepsPerSecond)
    {
        this.file = file;
        this.mixer = mixer;
        moods = new MoodChooser(file.Moods, stepsPerSecond);
        Dictionary<string, PlayedSong> players = [];
        songsOfPlaces = [];

        foreach ((string name, MusicPlaceEntry entry) in file.Places ?? new Dictionary<string, MusicPlaceEntry>())
        {
            string songFile = entry.Song ?? file.Song!;
            players.TryAdd(songFile, new PlayedSong(songs[songFile], file.GetState(entry, moods.Resting)));
            songsOfPlaces.Add(name, players[songFile]);
        }

        if (file.Song is string usual)
        {
            players.TryAdd(usual, new PlayedSong(songs[usual], file.GetState(null, moods.Resting)));
            usualSong = players[usual];
        }
    }

    /// <summary>Gets the name of the mood that is heard, or that was asked for.</summary>
    public string Mood => file.Moods[moods.Current].Name;

    /// <summary>Gets the place that was named in the last step, or null.</summary>
    public string? Place { get; private set; }

    /// <summary>
    /// Gets what plays the song of the place, or null before the first step. Use it to show where the song is. Its states, its beginning and its end
    /// are changed by this class.
    /// </summary>
    public SongPlayer? Player => current?.Player;

    /// <summary>Gets how loud the music was asked to be in the last step. The player's setting comes on top.</summary>
    public float Volume { get; private set; }

    /// <summary>Gets the state that the song was asked for in the last step, or null when it needed no other one.</summary>
    public string? RequestedState { get; private set; }

    /// <summary>Gets the name of the short tune that the song was asked for in the last step, or null.</summary>
    public string? RequestedTune { get; private set; }

    /// <summary>Gets whether a short tune plays, or waits for the next beat.</summary>
    public bool IsTunePlaying => Player is SongPlayer player && (player.Stinger is not null || player.NextStinger is not null);

    /// <summary>Gets whether the song was asked to end, or has ended already.</summary>
    public bool IsEnding => current?.IsEnding == true;

    /// <summary>Reads the file and all its songs. Nothing is heard before the first <see cref="Step"/>.</summary>
    /// <remarks>This takes a moment, so do it while the game loads.</remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>music.json</c>.</param>
    /// <param name="mixer">What plays the music.</param>
    /// <param name="stepsPerSecond">How many steps of the game make one second.</param>
    /// <param name="names">The names that the game uses in its code, so that a missing one is found now. Null checks none.</param>
    /// <returns>The music.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file or a song is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how
    /// to correct them.
    /// </exception>
    public static GameMusic Load(GameData data, string fileName, SoundMixer mixer, int stepsPerSecond, GameMusicNames? names = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(mixer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        return data.ReadChecked(() =>
        {
            GameMusicFile file = data.Read(fileName, GameMusicFile.Format);
            byte[] contents = data.ReadBytes(fileName);
            ThrowIfAny(fileName, GameMusicCheck.FindMistakes(file, contents, names ?? new GameMusicNames()));

            Dictionary<string, Song> songs = (file.Places?.Values.Select(entry => entry.Song) ?? [])
                .Append(file.Song)
                .OfType<string>()
                .Distinct()
                .ToDictionary(name => name, name => Song.Load(data, name));
            ThrowIfAny(fileName, GameMusicCheck.FindMissingStates(file, contents, songs));
            return new GameMusic(file, songs, mixer, stepsPerSecond);
        });
    }

    /// <summary>Says whether a mood is true now. It stays so until this is called again.</summary>
    /// <param name="mood">The name of the mood in the file, such as "fight".</param>
    /// <param name="isTrue">Whether it is true.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such mood. The message lists those that there are.</exception>
    public void SetMood(string mood, bool isTrue)
    {
        for (int index = 0; index < file.Moods.Count; index++)
        {
            if (file.Moods[index].Name == mood)
            {
                moods.Set(index, isTrue);
                return;
            }
        }

        throw new ArgumentException(
            $"There is no mood '{mood}'. {GameMusicCheck.Advise(mood, file.Moods.Select(entry => entry.Name))}", nameof(mood));
    }

    /// <summary>Goes to the last mood of the file at once, for example when the player begins again. No mood is true after it.</summary>
    public void CalmDown()
    {
        moods.CalmDown();
    }

    /// <summary>Asks for the short tune for something that happened. The next <see cref="Step"/> plays it.</summary>
    /// <remarks>When a more important one is asked for before that step, only that one is heard.</remarks>
    /// <param name="tune">The name of the tune in the file, such as "questFinished".</param>
    /// <returns>
    /// False when the file gives no tune for it, or the player has switched the music off. Then a sound can say it instead.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when there is no such tune. The message lists those that there are.</exception>
    public bool Play(string tune)
    {
        for (int index = 0; index < file.Tunes?.Count; index++)
        {
            if (file.Tunes[index].Name == tune)
            {
                return Play(index);
            }
        }

        throw new ArgumentException(
            $"There is no tune '{tune}'. {GameMusicCheck.Advise(tune, file.Tunes?.Select(entry => entry.Name) ?? [])}", nameof(tune));
    }

    /// <summary>Goes on by one step. Call it once in each step of the game, also in menus.</summary>
    /// <param name="place">Where the player is, with a name from the file, or null when the music is the same everywhere.</param>
    /// <param name="screen">What the player looks at. It decides how loud the music is.</param>
    /// <param name="isGoingOn">Whether the game goes on. While it does not, the mood stays, and no time of a mood goes by.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such place. The message lists those that there are.</exception>
    public void Step(string? place = null, MusicScreen screen = MusicScreen.Playing, bool isGoingOn = true)
    {
        RequestedState = null;
        RequestedTune = null;
        GoTo(place);

        if (isGoingOn)
        {
            moods.Step();
        }

        PlayedSong song = current!;
        string state = file.GetState(this.place, moods.Current);

        if (song.AskFor(state))
        {
            RequestedState = state;
        }

        PlayNewTune(song.Player);

        if (isEndWaiting && !IsTunePlaying)
        {
            isEndWaiting = false;
            song.End();
        }

        Volume = FindVolume(screen);
        mixer.PlayMusic(song.Player, Volume, (hasBegun ? file.FadeSeconds : file.FadeInSeconds) ?? 0f);
        hasBegun = true;
    }

    /// <summary>
    /// Lets the song play its outro and end, for example after the finish of a race. Nothing is heard after it until
    /// <see cref="BeginAgain"/>, or until the player comes to a place with another song.
    /// </summary>
    /// <param name="waitsForTune">Whether the outro waits until no short tune plays any more.</param>
    public void End(bool waitsForTune = false)
    {
        if (waitsForTune || current is null)
        {
            isEndWaiting = true;
        }
        else
        {
            current.End();
        }
    }

    /// <summary>Begins the song again with its intro, for example with a new race. It need not have ended before.</summary>
    /// <remarks>Before the first <see cref="Step"/> this does nothing, because the song begins with its intro then.</remarks>
    public void BeginAgain()
    {
        isEndWaiting = false;
        current?.BeginAgain();
    }

    /// <summary>Writes down what the music was asked for and what it plays, for the state report of the game.</summary>
    /// <param name="state">The group to write into, such as <c>state.AddGroup("music")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("mood", Mood);
        state.Add("place", Place);
        state.Add("song", Player?.Name);
        state.Add("askedState", current?.AskedState);
        state.Add("state", Player?.State);
        state.Add("nextState", Player?.NextState);
        state.Add("askedTune", RequestedTune);
        state.Add("tune", Player?.Stinger?.ToString());
        state.Add("nextTune", Player?.NextStinger?.ToString());
        state.Add("section", Player?.Position.Section.ToString());
        state.Add("isEnding", IsEnding);
        state.Add("hasEnded", Player?.HasEnded == true);
    }

    private static void ThrowIfAny(string fileName, IReadOnlyList<string> mistakes)
    {
        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(
                MusicErrorCodes.WrongGameMusic, string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {mistake}")));
        }
    }

    private bool Play(int tune)
    {
        if (file.Tunes![tune].Tune is null || mixer.MusicVolume <= 0f)
        {
            return false;
        }

        // The most important one comes first in the file.
        newTune = Math.Min(newTune ?? tune, tune);
        return true;
    }

    /// <summary>Finds the song of a place. A song that is left goes back to its resting mood.</summary>
    private void GoTo(string? newPlace)
    {
        if (current is not null && newPlace == Place)
        {
            return;
        }

        PlayedSong song = FindSong(newPlace);

        if (current is not null && current != song)
        {
            // When the player comes back, it must not begin in the middle of a fight that is long over.
            current.AskFor(file.GetState(place, moods.Resting));
            moods.Rest();
            isEndWaiting = false;

            if (song.IsEnding)
            {
                song.BeginAgain();
            }
        }

        current = song;
        Place = newPlace;
        place = newPlace is null ? null : file.Places![newPlace];
    }

    private PlayedSong FindSong(string? newPlace)
    {
        if (newPlace is null)
        {
            return usualSong ?? throw new ArgumentException(
                "The file has no 'song' for all places, so say where the player is. " + GameMusicCheck.Advise("", songsOfPlaces.Keys), nameof(newPlace));
        }

        return songsOfPlaces.GetValueOrDefault(newPlace)
            ?? throw new ArgumentException($"There is no place '{newPlace}'. {GameMusicCheck.Advise(newPlace, songsOfPlaces.Keys)}", nameof(newPlace));
    }

    private void PlayNewTune(SongPlayer player)
    {
        if (newTune is int tune)
        {
            newTune = null;
            RequestedTune = file.Tunes![tune].Name;
            player.PlayStinger(file.Tunes[tune].Tune!.Value, random);
        }
    }

    private float FindVolume(MusicScreen screen)
    {
        return screen switch
        {
            MusicScreen.Playing => file.Volume,
            MusicScreen.Menu => file.MenuVolume ?? file.Volume,
            MusicScreen.Pause => file.PauseVolume ?? file.MenuVolume ?? file.Volume,
            _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, "There is no such screen."),
        };
    }
}
