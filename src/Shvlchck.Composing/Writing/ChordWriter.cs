// 261230_code
// 261230_documentation
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>Writes the parts that follow the chords: the bass, the harmony and the pad.</summary>
internal static class ChordWriter
{
    // Each part counts from its own C.
    public const int BassOctave = 36;
    public const int PadOctave = 48;
    public const int HarmonyOctave = 60;

    public static IReadOnlyList<Note> WriteBass(RandomStream random, Genre genre, IReadOnlyList<int> chords, ScoreKey key)
    {
        PatternHit[] pattern = random.Pick(genre.Bass);
        return
        [
            .. chords.SelectMany((chord, bar) => pattern.Select(hit => new Note(
                NoteTimes.GetStart(bar, hit.Step),
                NoteTimes.GetLength(hit.Length),
                key.GetPitch(BassOctave, chord + hit.Degrees[0]),
                Velocity: 100))),
        ];
    }

    /// <summary>Plays the notes of each chord one by one, or whole chords in a rhythm.</summary>
    public static IReadOnlyList<Note> WriteHarmony(RandomStream random, Genre genre, IReadOnlyList<int> chords, ScoreKey key)
    {
        return genre.Arpeggios.Count > 0
            ? WriteArpeggios(random, genre, chords, key)
            : WriteChords(random.Pick(genre.Chords), chords, key);
    }

    private static IReadOnlyList<Note> WriteArpeggios(
        RandomStream random, Genre genre, IReadOnlyList<int> chords, ScoreKey key)
    {
        int[] order = random.Pick(genre.Arpeggios);
        int stepsPerNote = random.NextBool(percent: 60) ? 1 : 2;
        int notesPerBar = MusicTime.StepsPerBar / stepsPerNote;
        return
        [
            .. chords.SelectMany((chord, bar) => Enumerable.Range(0, notesPerBar).Select(index => new Note(
                NoteTimes.GetStart(bar, index * stepsPerNote),
                NoteTimes.GetLength(stepsPerNote),
                key.GetPitch(HarmonyOctave, chord + order[index % order.Length]),
                Velocity: index % 4 == 0 ? 80 : 64))),
        ];
    }

    private static IReadOnlyList<Note> WriteChords(PatternHit[] pattern, IReadOnlyList<int> chords, ScoreKey key)
    {
        return
        [
            .. from bar in Enumerable.Range(0, chords.Count)
               from hit in pattern
               from degree in hit.Degrees
               select new Note(
                   NoteTimes.GetStart(bar, hit.Step),
                   NoteTimes.GetLength(hit.Length),
                   key.GetPitch(HarmonyOctave, chords[bar] + degree),
                   Velocity: hit.Step == 0 ? 76 : 62),
        ];
    }

    /// <summary>Holds one chord for each bar. A chord that comes again right away is held on, for as long as the genre allows.</summary>
    public static IReadOnlyList<Note> WritePad(RandomStream random, Genre genre, IReadOnlyList<int> chords, ScoreKey key)
    {
        int[] voicing = random.Pick(genre.PadVoicings);
        List<Note> notes = [];
        int bar = 0;

        while (bar < chords.Count)
        {
            int start = NoteTimes.GetStart(bar, step: 0);
            int chord = chords[bar];
            int barCount = chords.Skip(bar).Take(genre.PadHold).TakeWhile(next => next == chord).Count();
            int length = NoteTimes.GetLength(barCount * MusicTime.StepsPerBar);
            notes.AddRange(voicing.Select(degree => new Note(start, length, key.GetPitch(PadOctave, chord + degree), Velocity: 58)));
            bar += barCount;
        }

        return NoteTimes.Sort(notes);
    }
}
