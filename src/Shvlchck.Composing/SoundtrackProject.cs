// 261230_code
// 261230_documentation
using Shvlchck.Composing.Writing;
using Shvlchck.Core;
using Shvlchck.Music;
using Shvlchck.Music.Arranging;
using Shvlchck.Music.Notes;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing;

/// <summary>Everything in a project file of the Soundtrack Editor. It never changes: every change gives a new one.</summary>
/// <param name="Song">What decides how the song sounds. The music library plays it.</param>
/// <param name="Style">The name of the style that the sounds were taken from.</param>
/// <param name="Recorded">Which recorded instruments play it when there is a SoundFont.</param>
/// <param name="SoundFont">The path of the SoundFont, or null for the synths.</param>
/// <param name="Locks">What a new variation must not change.</param>
/// <param name="Details">What people wrote about the song.</param>
/// <param name="SavedArrangement">How the editor played the song when it saved the file, or null.</param>
internal sealed record SoundtrackProject(
    SongProject Song,
    string Style,
    RecordedInstruments Recorded,
    string? SoundFont = null,
    SongLocks Locks = default,
    ProjectDetails? Details = null,
    SavedArrangement? SavedArrangement = null)
{
    /// <summary>The version of the code that turns a mood and a remix into other notes. Files have it.</summary>
    private const int ArrangerVersion = 1;

    /// <summary>The highest frequency when nothing is cut off, in hertz.</summary>
    private const float OpenCutoff = 16_000;

    /// <summary>The highest pitch of MIDI, which files can have.</summary>
    private const int HighestPitch = 127;

    public ProjectDetails Details { get; init; } = Details ?? new ProjectDetails();

    /// <summary>Gets the tempo that is heard, after the mood and the remix changed it.</summary>
    public double PlayedBeatsPerMinute => Song.BeatsPerMinute * Arrange().TempoScale;

    /// <summary>Composes a new song. The same seed always gives the same one.</summary>
    /// <param name="seed">The number that the song follows from.</param>
    /// <param name="genre">The name of the genre, such as "Adventure".</param>
    /// <param name="style">The name of the style that gives the song its sound, such as "Chiptune".</param>
    /// <exception cref="ShvlchckException">Thrown when there is no such genre or style.</exception>
    public static SoundtrackProject Compose(ulong seed, string genre, string style)
    {
        Score score = Composer.Compose(seed, genre);
        StyleSettings settings = StyleSettings.Find(style);
        SongProject song = new(
            score,
            score.BeatsPerMinute,
            Octave: 0,
            settings.Instruments,
            settings.Mixer,
            Mood: default,
            Remix.None,
            StateSettings.BuiltIn,
            new LayerThresholds(),
            BuiltInStingers.All);
        return new SoundtrackProject(song, style, RecordedInstruments.Create(settings.IsSampled, genre));
    }

    /// <summary>Composes the song of a template.</summary>
    public static SoundtrackProject Compose(SongTemplate template)
    {
        SoundtrackProject project = Compose(template.Seed, template.Genre, template.Style);
        return project with { Song = project.Song with { Mood = template.Mood, Remix = template.Remix } };
    }

    /// <summary>
    /// Gives the song as it is played, with its mood and remix. A saved arrangement is used for as long as it fits to the notes, the
    /// mood and the remix, so that a song keeps its sound when the code that arranges it changes.
    /// </summary>
    /// <remarks>This takes a moment, so an editor should keep the result until one of the three changes.</remarks>
    public Arrangement Arrange()
    {
        return SavedArrangement is not null && SavedArrangement.Fingerprint == CreateFingerprint()
            ? new Arrangement(SavedArrangement.Score ?? Song.Score, SavedArrangement.TempoScale, SavedArrangement.Cutoff)
            : KeepInRange(Arranger.Arrange(Song.Score, Song.Mood, Song.Remix));
    }

    /// <summary>
    /// A mood or a remix can move a very high or low note further than any instrument goes. Without this, a song could be saved that
    /// cannot be opened again. Other octaves of the same note fit to the song best.
    /// </summary>
    private static Arrangement KeepInRange(Arrangement arrangement)
    {
        bool isInRange = Enum.GetValues<SongSection>().All(kind => arrangement.Score[kind].Tracks.All(track => track.Notes.All(IsInRange)));
        return isInRange
            ? arrangement
            : arrangement with
            {
                Score = arrangement.Score.ChangeSections(section => section with
                {
                    Tracks = [.. section.Tracks.Select(track => track with { Notes = NoteTimes.Sort(track.Notes.Select(MoveIntoRange)) })],
                }),
            };
    }

    private static bool IsInRange(Note note)
    {
        return note.Pitch is >= 0 and <= HighestPitch;
    }

    private static Note MoveIntoRange(Note note)
    {
        const int SemitonesPerOctave = 12;

        while (!IsInRange(note))
        {
            note = note with { Pitch = note.Pitch + (note.Pitch < 0 ? SemitonesPerOctave : -SemitonesPerOctave) };
        }

        return note;
    }

    /// <summary>Gives the arrangement for the file, or null when the song is played exactly as it was composed.</summary>
    internal SavedArrangement? CreateSavedArrangement()
    {
        Arrangement arrangement = Arrange();
        bool hasOtherNotes = !ReferenceEquals(arrangement.Score, Song.Score);

        if (!hasOtherNotes && arrangement.TempoScale == 1 && arrangement.Cutoff == OpenCutoff)
        {
            return null;
        }

        string fingerprint = CreateFingerprint();
        return SavedArrangement?.Fingerprint == fingerprint
            ? SavedArrangement
            : new SavedArrangement(
                ArrangerVersion,
                fingerprint,
                arrangement.TempoScale,
                arrangement.Cutoff,
                hasOtherNotes ? arrangement.Score : null);
    }

    private string CreateFingerprint()
    {
        return Fingerprint.Create(Song.Score, Song.Mood, Song.Remix);
    }
}

/// <summary>What people wrote about a song. Every text can be empty.</summary>
internal sealed record ProjectDetails(
    string Name = "",
    string Description = "",
    string Author = "",
    string Version = "",
    string Notes = "",
    string Notices = "",
    string Website = "");

/// <summary>A song with its mood and remix, as it was played when the file was saved.</summary>
/// <param name="ArrangerVersion">The version of the code that made it.</param>
/// <param name="Fingerprint">Tells which notes, mood and remix it was made from.</param>
/// <param name="TempoScale">What the tempo is multiplied with.</param>
/// <param name="Cutoff">Frequencies above this one are weakened, in hertz.</param>
/// <param name="Score">The changed notes, or null when only the tempo or the frequencies change.</param>
internal sealed record SavedArrangement(
    int ArrangerVersion, string Fingerprint, double TempoScale, float Cutoff, Score? Score);
