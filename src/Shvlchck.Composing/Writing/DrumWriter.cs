// 261230_code
// 261230_documentation
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>Writes the drums and the percussion.</summary>
internal static class DrumWriter
{
    // The numbers of the drums are those of MIDI.
    public const int BassDrum = 36;
    public const int OpenHat = 46;

    private const int Snare = 38;
    private const int ClosedHat = 42;
    private const int Tom = 45;

    /// <summary>The snare fill is in the last bar of each four, and has one hit on each of the last three steps.</summary>
    private const int BarsPerFill = 4;
    private const int FirstFillStep = MusicTime.StepsPerBar - 3;

    private const int StepsPerBeat = MusicTime.StepsPerBar / MusicTime.BeatsPerBar;

    public static IReadOnlyList<Note> WriteDrums(RandomStream random, Genre genre, int barCount)
    {
        int[] kicks = random.Pick(genre.Kicks);
        int stepsBetweenHats = genre.HatEvery[random.NextBool(genre.HatChance) ? 0 : 1];
        List<Note> notes = [];

        for (int bar = 0; bar < barCount; bar++)
        {
            notes.AddRange(kicks.Select(step => NoteTimes.Hit(bar, step, BassDrum, velocity: 110)));
            notes.AddRange(genre.Snares.Select(step => NoteTimes.Hit(bar, step, Snare, velocity: 100)));
            AddHats(notes, bar, stepsBetweenHats);

            if (genre.Fill && bar % BarsPerFill == BarsPerFill - 1)
            {
                AddFill(notes, bar);
            }
        }

        return NoteTimes.Sort(notes);
    }

    public static IReadOnlyList<Note> WritePercussion(RandomStream random, Genre genre, int barCount)
    {
        const int OpenHatStep = 14;
        int[] toms = random.Pick(genre.Toms);
        List<Note> notes = [];

        for (int bar = 0; bar < barCount; bar++)
        {
            notes.AddRange(toms.Select(step => NoteTimes.Hit(bar, step, Tom, velocity: 90)));

            if (genre.Shaker)
            {
                // The shaker is on every second step, between the hats of the drums.
                for (int step = 1; step < MusicTime.StepsPerBar; step += 2)
                {
                    notes.Add(NoteTimes.Hit(bar, step, ClosedHat, velocity: 55));
                }

                notes.Add(NoteTimes.Hit(bar, OpenHatStep, OpenHat, velocity: 60));
            }
        }

        return NoteTimes.Sort(notes);
    }

    private static void AddHats(List<Note> notes, int bar, int stepsBetweenHats)
    {
        if (stepsBetweenHats == 0)
        {
            return;
        }

        for (int step = 0; step < MusicTime.StepsPerBar; step += stepsBetweenHats)
        {
            notes.Add(NoteTimes.Hit(bar, step, ClosedHat, velocity: step % StepsPerBeat == 0 ? 70 : 50));
        }
    }

    /// <summary>Each hit is louder than the one before it.</summary>
    private static void AddFill(List<Note> notes, int bar)
    {
        for (int step = FirstFillStep; step < MusicTime.StepsPerBar; step++)
        {
            notes.Add(NoteTimes.Hit(bar, step, Snare, velocity: 60 + ((step - FirstFillStep) * 15)));
        }
    }
}
