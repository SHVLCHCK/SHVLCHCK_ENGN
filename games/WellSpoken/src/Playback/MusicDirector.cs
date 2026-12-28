// 261228_code
// 261228_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Music;
using Shvlchck.Scenes;

namespace Shvlchck.Games.WellSpoken.Playback;

/// <summary>
/// Chooses what goes on in the background: which state the song is in, which of its tunes plays, and which quiet sound belongs to the place.
/// The state follows the place and who is there, and not who says a line.
/// </summary>
internal sealed class MusicDirector
{
    private readonly GameData data;
    private readonly SoundMixer mixer;
    private readonly Song loadedSong;
    private readonly SongPlayer song;
    private readonly RandomNumbers random;
    private readonly Dictionary<string, Sound> loadedSounds = new(StringComparer.Ordinal);

    private GameFiles files;
    private SoundLoop? ambient;
    private string? ambientName;
    private int stepsOfSilence;

    /// <exception cref="ShvlchckException">Thrown when the song has no state that sounds.json names.</exception>
    public MusicDirector(GameData data, GameFiles files, SoundMixer mixer, RandomNumbers random)
    {
        this.data = data;
        this.files = files;
        this.mixer = mixer;
        this.random = random;
        loadedSong = Song.Load(data, files.Sounds.Song);
        ThrowIfWrong(files);
        song = new SongPlayer(loadedSong, files.Sounds.States.Menus);
        State = files.Sounds.States.Menus;
        mixer.PlayMusic(song, files.Sounds.MusicVolume, files.Sounds.SecondsOfMusicFade);
    }

    /// <summary>The state of the song that was asked for last.</summary>
    public string State { get; private set; }

    /// <summary>The quiet sound of the place, or null when there is none.</summary>
    public string? Ambient => ambientName;

    /// <summary>Everything that was asked of the song, in order, for tests.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>Checks that the song has every state that files name. Call it before <see cref="Use"/>, while nothing has changed yet.</summary>
    /// <exception cref="ShvlchckException">Thrown when a state is missing.</exception>
    public void ThrowIfWrong(GameFiles newFiles)
    {
        SongStates states = newFiles.Sounds.States;

        foreach (string state in (string[])[states.Menus, states.Village, states.Well, states.Badger, states.Jar])
        {
            if (!loadedSong.StateNames.Contains(state, StringComparer.Ordinal))
            {
                throw DataMistake.In(
                    SoundsFile.FileName,
                    [$"The song has no state '{state}'. Correct the name in 'states'. These exist: {string.Join(", ", loadedSong.StateNames)}. "
                        + "After a change in the song itself, start the game again."]);
            }
        }
    }

    /// <summary>Uses files that were read again. The song goes on.</summary>
    public void Use(GameFiles newFiles)
    {
        files = newFiles;
        StopAmbient();
        loadedSounds.Clear();
    }

    /// <summary>Follows the game for one step.</summary>
    /// <param name="stage">Where the story is, or what is behind the title.</param>
    /// <param name="isInMenu">Whether a menu is open.</param>
    /// <param name="isSpeaking">Whether somebody speaks now.</param>
    /// <param name="stingers">The tunes that the scenes asked for. They are taken away.</param>
    /// <param name="stepsPerSecond">How often this is called.</param>
    public void Step(Stage stage, bool isInMenu, bool isSpeaking, Queue<SongStinger>? stingers, int stepsPerSecond)
    {
        Ask(isInMenu ? files.Sounds.States.Menus : FindState(stage, stepsPerSecond));
        StepAmbient(stage, isSpeaking);

        while (stingers is not null && stingers.TryDequeue(out SongStinger stinger))
        {
            Asked.Add($"stinger:{stinger}");
            song.PlayStinger(stinger, random);
        }
    }

    private void Ask(string state)
    {
        if (state != State)
        {
            State = state;
            Asked.Add($"state:{state}");
            song.SetState(state);
        }
    }

    /// <summary>The silence after a jar belongs to the jar, so the music does not come back at once.</summary>
    private string FindState(Stage stage, int stepsPerSecond)
    {
        SongStates states = files.Sounds.States;

        if (stage.People.Any(person => WellSpokenDirection.IsOpen(stage, person.Name)))
        {
            stepsOfSilence = (int)MathF.Round(files.Sounds.SecondsOfSilenceAfterJar * stepsPerSecond);
            return states.Jar;
        }

        if (stepsOfSilence > 0)
        {
            stepsOfSilence--;
            return states.Jar;
        }

        if (stage.Has(files.Sounds.Cues.Badger))
        {
            return states.Badger;
        }

        PlaceMusic music = stage.Place is string place ? files.Places.Places[place].Music : PlaceMusic.Village;
        return music switch
        {
            PlaceMusic.Well => states.Well,
            PlaceMusic.Badger => states.Badger,
            _ => states.Village,
        };
    }

    /// <summary>A sound that goes on is not begun again when the next place has the same one.</summary>
    private void StepAmbient(Stage stage, bool isSpeaking)
    {
        string? wanted = stage.Place is string place ? files.Places.Places[place].Sound : null;

        if (wanted != ambientName)
        {
            StopAmbient();

            if (wanted is not null)
            {
                SoundEntry entry = files.Sounds.Sounds[wanted];
                ambient = mixer.PlayLoop(Load(entry.File), entry.Volume);
                ambientName = wanted;
            }
        }

        if (ambient is not null && ambientName is not null)
        {
            float volume = files.Sounds.Sounds[ambientName].Volume;
            ambient.Volume = isSpeaking ? volume * files.Sounds.AmbientWhileSpeaking : volume;
        }
    }

    private Sound Load(string file)
    {
        if (!loadedSounds.TryGetValue(file, out Sound? sound))
        {
            sound = Sound.Load(data, file);
            loadedSounds.Add(file, sound);
        }

        return sound;
    }

    private void StopAmbient()
    {
        ambient?.Stop();
        ambient = null;
        ambientName = null;
    }
}
