// 261230_code
// 261230_documentation
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>Writes the melody, and the counter-melody that answers it.</summary>
internal static class TuneWriter
{
    /// <summary>The C from which the melody counts.</summary>
    public const int MelodyOctave = 72;

    /// <summary>The bars go in groups of this many, and the last one of each has a rhythm of its own.</summary>
    private const int BarsPerPhrase = 4;

    private const int StepsPerBeat = MusicTime.StepsPerBar / MusicTime.BeatsPerBar;
    private const int StepsPerHalfBar = MusicTime.StepsPerBar / 2;

    private const int LowestDegree = -1;
    private const int HighestDegree = 9;

    /// <summary>How far the melody goes from one note to the next, in places of the scale. Small steps are more likely.</summary>
    private static readonly int[] MelodySteps = [-2, -1, -1, 1, 1, 2];

    public static IReadOnlyList<Note> WriteMelody(RandomStream random, Genre genre, IReadOnlyList<int> chords, ScoreKey key)
    {
        const int FirstDegree = 4;
        PhraseRhythm rhythm = PhraseRhythm.Pick(random, genre.Rhythms);
        List<Note> notes = [];
        List<int> firstBars = [];
        int repeatedCount = 0;
        int degree = FirstDegree;

        for (int bar = 0; bar < chords.Count; bar++)
        {
            // The fifth and sixth bar repeat the first two, so that people recognize the tune.
            bool isRepeating = bar is BarsPerPhrase or BarsPerPhrase + 1;

            foreach (PatternHit hit in rhythm.GetBar(bar))
            {
                degree = isRepeating && repeatedCount < firstBars.Count
                    ? firstBars[repeatedCount++]
                    : Math.Clamp(degree + random.Pick(MelodySteps), LowestDegree, HighestDegree);

                if (hit.Step % StepsPerHalfBar == 0)
                {
                    degree = ScoreKey.FindChordDegree(degree, chords[bar]);
                }

                if (bar < 2)
                {
                    firstBars.Add(degree);
                }

                notes.Add(new Note(
                    NoteTimes.GetStart(bar, hit.Step),
                    NoteTimes.GetLength(hit.Length),
                    key.GetPitch(MelodyOctave, degree),
                    Velocity: hit.Step == 0 ? 104 : 88));
            }
        }

        // The last note belongs to the last chord, so that the section leads well into the next one.
        int lastDegree = ScoreKey.FindChordDegree(degree, chords[^1]);
        notes[^1] = notes[^1] with { Pitch = key.GetPitch(MelodyOctave, lastDegree) };
        return notes;
    }

    /// <summary>Writes a quieter tune with its own rhythm, which stays below the melody.</summary>
    public static IReadOnlyList<Note> WriteCounterMelody(
        RandomStream random, Genre genre, IReadOnlyList<int> chords, IReadOnlyList<Note> melody, ScoreKey key)
    {
        const int WantedDistance = 6;
        const int LeastDistance = 3;

        // Two semitones above the octave of the melody, for when the counter-melody begins first.
        const int PitchWithoutMelody = MelodyOctave + 2;

        PhraseRhythm rhythm = PhraseRhythm.Pick(random, genre.CounterRhythms);
        List<Note> notes = [];

        for (int bar = 0; bar < chords.Count; bar++)
        {
            foreach (PatternHit hit in rhythm.GetBar(bar))
            {
                int start = NoteTimes.GetStart(bar, hit.Step);
                int melodyPitch = melody.LastOrDefault(note => note.Start <= start).Pitch;

                if (melodyPitch == 0)
                {
                    melodyPitch = PitchWithoutMelody + key.Tonic;
                }

                bool isOnBeat = hit.Step % StepsPerBeat == 0;
                int pitch = FindPitch(
                    melodyPitch - WantedDistance, melodyPitch - LeastDistance, isOnBeat ? chords[bar] : null, key);
                notes.Add(new Note(start, NoteTimes.GetLength(hit.Length), pitch, Velocity: isOnBeat ? 66 : 56));
            }
        }

        return notes;
    }

    /// <summary>Finds the pitch of the key that is closest to the wanted one.</summary>
    /// <param name="wanted">The pitch to be close to.</param>
    /// <param name="highest">The highest pitch that may be used.</param>
    /// <param name="chord">The chord that the pitch must belong to, or null when any note of the key is good.</param>
    /// <param name="key">The key.</param>
    private static int FindPitch(int wanted, int highest, int? chord, ScoreKey key)
    {
        const int LowestOctave = 48;
        const int MostDistance = 12;

        for (int distance = 0; distance <= MostDistance; distance++)
        {
            foreach (int pitch in (ReadOnlySpan<int>)[wanted - distance, wanted + distance])
            {
                bool isInRange = pitch >= LowestOctave + key.Tonic && pitch <= highest;

                if (isInRange && key.HasPitch(pitch) && (chord is null || key.IsInChord(pitch, chord.Value)))
                {
                    return pitch;
                }
            }
        }

        return chord is null ? Math.Min(wanted, highest) : FindPitch(wanted, highest, chord: null, key);
    }

    /// <summary>Two bars of rhythm that take turns, and another one that ends each phrase.</summary>
    private readonly record struct PhraseRhythm(PatternHit[] Even, PatternHit[] Odd, PatternHit[] Last)
    {
        public static PhraseRhythm Pick(RandomStream random, IReadOnlyList<PatternHit[]> rhythms)
        {
            PatternHit[] even = random.Pick(rhythms);
            PatternHit[] odd = random.Pick(rhythms);
            PatternHit[] last = random.Pick(rhythms);
            return new PhraseRhythm(even, odd, last);
        }

        public PatternHit[] GetBar(int bar)
        {
            if (bar % BarsPerPhrase == BarsPerPhrase - 1)
            {
                return Last;
            }

            return bar % 2 == 0 ? Even : Odd;
        }
    }
}
