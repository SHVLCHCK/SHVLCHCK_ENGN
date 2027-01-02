// 261230_code
// 261230_documentation
using Shvlchck.Composing.Writing;
using Shvlchck.Core;
using Shvlchck.Music;
using Shvlchck.Music.Arranging;
using Shvlchck.Music.Notes;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing;

/// <summary>The changes to a project that need more than a new value. Each gives a new project and leaves the old one as it is.</summary>
internal static class ProjectChanges
{
    private static readonly IReadOnlyList<(Remix First, Remix Second)> OppositeRemixes =
    [
        (Remix.Simple, Remix.Complex),
        (Remix.Slower, Remix.Faster),
        (Remix.Sadder, Remix.Happier),
    ];

    /// <summary>Composes another song. The sounds, the mixer, the mood and the locked parts stay. Locked bars do not.</summary>
    /// <param name="project">The project.</param>
    /// <param name="seed">The number that the song follows from.</param>
    /// <exception cref="ShvlchckException">Thrown when the song has a genre that does not exist.</exception>
    public static SoundtrackProject ComposeAgain(this SoundtrackProject project, ulong seed)
    {
        return project.ReplaceScore(Composer.Compose(seed, project.Song.Score.Genre));
    }

    /// <summary>Composes a song from the same seed for another genre.</summary>
    /// <exception cref="ShvlchckException">Thrown when there is no such genre.</exception>
    public static SoundtrackProject ChangeGenre(this SoundtrackProject project, string genre)
    {
        SoundtrackProject changed = project.ReplaceScore(Composer.Compose(project.Song.Score.Seed, genre));
        return genre == project.Song.Score.Genre
            ? changed
            : changed with { Recorded = RecordedInstruments.Create(project.Recorded.IsSampled, genre) };
    }

    /// <summary>Takes the sounds and the mixer of another style.</summary>
    /// <exception cref="ShvlchckException">Thrown when there is no such style.</exception>
    public static SoundtrackProject ChangeStyle(this SoundtrackProject project, string style)
    {
        StyleSettings settings = StyleSettings.Find(style);
        return project with
        {
            Style = style,
            Song = project.Song with { Instruments = settings.Instruments, Mixer = settings.Mixer },
            Recorded = RecordedInstruments.Create(settings.IsSampled, project.Song.Score.Genre),
        };
    }

    /// <summary>Starts again from a template. Only the SoundFont and what people wrote about the song stay.</summary>
    public static SoundtrackProject UseTemplate(this SoundtrackProject project, SongTemplate template)
    {
        return SoundtrackProject.Compose(template) with { SoundFont = project.SoundFont, Details = project.Details };
    }

    /// <summary>Composes everything that is not locked again, for the same key and chords.</summary>
    /// <param name="project">The project.</param>
    /// <param name="seed">The number that the new notes follow from.</param>
    /// <exception cref="ShvlchckException">Thrown when the song has a genre that does not exist.</exception>
    public static SoundtrackProject Vary(this SoundtrackProject project, ulong seed)
    {
        return project.ChangeScore(Composer.Vary(project.Song.Score, seed, project.Locks));
    }

    /// <summary>Turns a remix on or off. Turning one on turns its opposite off.</summary>
    public static SoundtrackProject ToggleRemix(this SoundtrackProject project, Remix remix)
    {
        Remix remixes = project.Song.Remix ^ remix;

        foreach ((Remix first, Remix second) in OppositeRemixes)
        {
            if (remix == first)
            {
                remixes &= ~second;
            }
            else if (remix == second)
            {
                remixes &= ~first;
            }
        }

        return project with { Song = project.Song with { Remix = remixes } };
    }

    /// <summary>
    /// Makes the notes and the tempo that are heard the song itself, so that they can be changed. The mood and the remix are used up.
    /// </summary>
    public static SoundtrackProject KeepArrangement(this SoundtrackProject project)
    {
        Arrangement arrangement = project.Arrange();
        double beatsPerMinute = project.Song.BeatsPerMinute * arrangement.TempoScale;
        return project with
        {
            Song = project.Song with
            {
                Score = arrangement.Score,
                BeatsPerMinute = Math.Max(1, (int)Math.Round(beatsPerMinute)),
                Mood = default,
                Remix = Remix.None,
            },
        };
    }

    /// <summary>Whether the notes that are heard are those of the song. Only then does changing a note make sense.</summary>
    public static bool CanChangeNotes(this SoundtrackProject project)
    {
        return ReferenceEquals(project.Arrange().Score, project.Song.Score);
    }

    /// <summary>
    /// Removes the note at a place, or adds one when there is none. A pitch that is not in the key becomes the next lower one that is.
    /// Nothing happens outside the section, or while <see cref="CanChangeNotes"/> says no.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="section">The section.</param>
    /// <param name="part">The part that plays the note.</param>
    /// <param name="tick">The time from the start of the section, in ticks.</param>
    /// <param name="pitch">The pitch as in MIDI, or the drum.</param>
    public static SoundtrackProject ToggleNote(
        this SoundtrackProject project, SongSection section, SongLayer part, int tick, int pitch)
    {
        const int HighestPitch = 127;
        const int AddedVelocity = 96;
        const int DrumLength = MusicTime.TicksPerStep / 2;
        const int NoteLength = MusicTime.TicksPerStep * 7 / 4;

        Score score = project.Song.Score;
        int sectionLength = score[section].LengthInTicks;
        int usedPitch = part.IsDrums() ? pitch : LowerIntoKey(pitch, new ScoreKey(score.Tonic, score.Mode));

        if (pitch is < 0 or > HighestPitch || usedPitch < 0 || tick < 0 || tick >= sectionLength || !project.CanChangeNotes())
        {
            return project;
        }

        IReadOnlyList<Note> notes = score[section].Tracks.Single(track => track.Role == part).Notes;
        List<Note> notesThere = [.. notes.Where(note => note.Pitch == usedPitch && IsAt(note, tick))];

        // Except also removes notes that are there twice, as the editor does.
        IEnumerable<Note> changedNotes = notesThere.Count > 0 ? notes.Except(notesThere) : [.. notes, CreateNote()];
        return project.ChangeScore(ReplaceNotes(score, section, part, changedNotes));

        Note CreateNote()
        {
            int start = tick / MusicTime.TicksPerStep * MusicTime.TicksPerStep;
            int length = part.IsDrums() ? DrumLength : NoteLength;
            return new Note(start, Math.Min(length, sectionLength - start), usedPitch, AddedVelocity);
        }
    }

    /// <summary>A very short note can still be hit anywhere in its step.</summary>
    private static bool IsAt(Note note, int tick)
    {
        return note.Start <= tick && tick < note.Start + Math.Max(note.Length, MusicTime.TicksPerStep);
    }

    /// <summary>Gives a number below 0 when no pitch is low enough.</summary>
    private static int LowerIntoKey(int pitch, ScoreKey key)
    {
        while (pitch >= 0 && !key.HasPitch(pitch))
        {
            pitch--;
        }

        return pitch;
    }

    private static Score ReplaceNotes(Score score, SongSection section, SongLayer part, IEnumerable<Note> notes)
    {
        Section changed = score[section] with
        {
            Tracks = [.. score[section].Tracks.Select(track => track.Role == part ? track with { Notes = NoteTimes.Sort(notes) } : track)],
        };

        return section switch
        {
            SongSection.Intro => score with { Intro = changed },
            SongSection.A => score with { A = changed },
            SongSection.B => score with { B = changed },
            SongSection.C => score with { C = changed },
            SongSection.Break => score with { Break = changed },
            SongSection.Outro => score with { Outro = changed },
            _ => throw new ArgumentOutOfRangeException(nameof(section), section, "There is no such section."),
        };
    }

    private static SoundtrackProject ChangeScore(this SoundtrackProject project, Score score)
    {
        return project with { Song = project.Song with { Score = score } };
    }

    /// <summary>A new song has its own tempo, and its bars are not those that were locked.</summary>
    private static SoundtrackProject ReplaceScore(this SoundtrackProject project, Score score)
    {
        return project with
        {
            Song = project.Song with { Score = score, BeatsPerMinute = score.BeatsPerMinute },
            Locks = new SongLocks(project.Locks.Parts),
        };
    }
}
