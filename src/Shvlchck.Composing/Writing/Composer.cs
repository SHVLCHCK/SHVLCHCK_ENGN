// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Music;
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>
/// Composes a song from a genre and a seed: an intro of two bars, the sections A, B and C of eight bars each, a break of four bars
/// and an outro of two.
/// </summary>
/// <remarks>
/// The same seed must always give the same song, note for note and in the same order, as the Soundtrack Editor before it. Each part
/// of each section has random numbers of its own, from the names of the two, so those names must not change either.
/// </remarks>
internal static class Composer
{
    /// <summary>Raise this when a change gives an old seed other notes. Songs keep the version that they were composed with.</summary>
    public const int Version = 2;

    /// <summary>The chord that leads back home from the end of a break, as a place in the scale.</summary>
    private const int LeadingChord = 4;

    private const string OutroName = "outro";

    /// <exception cref="ShvlchckException">Thrown when there is no such genre.</exception>
    public static Score Compose(ulong seed, string genreName)
    {
        Genre genre = Genre.Find(genreName);

        // The order in which these numbers are taken decides every song, so nothing may be added in between.
        RandomStream random = new(seed, "setup");
        int tonic = random.Next(12);
        Mode mode = random.Pick(genre.Modes);
        int beatsPerMinute = genre.TempoMin + (4 * random.Next(genre.TempoSteps));
        SongChords chords = SongChords.Pick(random, genre.Progressions[mode]);

        SectionWriter writer = new(seed, genre, new ScoreKey(tonic, mode));
        return new Score(
            seed,
            Version,
            tonic,
            mode,
            beatsPerMinute,
            writer.Write("intro", [0, chords.A[^1]]),
            writer.Write("loop", chords.A),
            writer.Write("b", chords.B),
            writer.Write("c", chords.C),
            writer.WriteBreak("break", [.. chords.A.Take(3), LeadingChord]),
            writer.WriteOutro(OutroName),
            genre.Name);
    }

    /// <summary>
    /// Composes everything that is not locked again. The key, the tempo and the chords stay, so the new notes fit to those that
    /// were kept.
    /// </summary>
    /// <exception cref="ShvlchckException">Thrown when the song has a genre that does not exist.</exception>
    public static Score Vary(Score score, ulong seed, SongLocks locks)
    {
        SectionWriter writer = new(seed, Genre.Find(score.Genre), new ScoreKey(score.Tonic, score.Mode));
        return score with
        {
            Seed = seed,
            Intro = Vary(score, SongSection.Intro, writer, locks),
            A = Vary(score, SongSection.A, writer, locks),
            B = Vary(score, SongSection.B, writer, locks),
            C = Vary(score, SongSection.C, writer, locks),
            Break = Vary(score, SongSection.Break, writer, locks),
            Outro = Vary(score, SongSection.Outro, writer, locks),
        };
    }

    private static Section Vary(Score score, SongSection kind, SectionWriter writer, SongLocks locks)
    {
        Section old = score[kind];
        Section fresh = kind switch
        {
            SongSection.Outro => writer.WriteOutro(OutroName),
            SongSection.Break => writer.WriteBreak(old.Name, old.Chords),
            _ => writer.Write(old.Name, old.Chords),
        };

        return old with
        {
            Tracks =
            [
                .. old.Tracks.Select(track => locks.HasPart(track.Role)
                    ? track
                    : KeepLockedBars(track, fresh.Tracks.Single(other => other.Role == track.Role), old.LengthInTicks, kind, locks)),
            ],
        };
    }

    private static Track KeepLockedBars(Track old, Track fresh, int sectionLength, SongSection kind, SongLocks locks)
    {
        IEnumerable<Note> keptNotes = old.Notes.Where(IsLocked);
        IEnumerable<Note> newNotes = fresh.Notes.Where(note => note.Start < sectionLength && !IsLocked(note));

        // They are not sorted, because the order decides which voice of a synth plays a note, and it must be that of the editor.
        return old with { Notes = [.. keptNotes, .. newNotes] };

        bool IsLocked(Note note)
        {
            return locks.HasBar(kind, note.Start / MusicTime.TicksPerBar);
        }
    }
}
