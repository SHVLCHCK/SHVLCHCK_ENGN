// 261230_code
// 261230_documentation
using Shvlchck.Music;
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>Writes whole sections, with all seven parts.</summary>
internal sealed class SectionWriter(ulong seed, Genre genre, ScoreKey key)
{
    /// <param name="name">The name of the section. The random numbers follow from it.</param>
    /// <param name="chords">One chord for each bar.</param>
    public Section Write(string name, IReadOnlyList<int> chords)
    {
        IReadOnlyList<Note> melody = TuneWriter.WriteMelody(StartRandom(SongLayer.Melody), genre, chords, key);
        return new Section(
            name,
            chords.Count,
            chords,
            [
                new Track(SongLayer.Drums, DrumWriter.WriteDrums(StartRandom(SongLayer.Drums), genre, chords.Count)),
                new Track(SongLayer.Bass, ChordWriter.WriteBass(StartRandom(SongLayer.Bass), genre, chords, key)),
                new Track(SongLayer.Harmony, ChordWriter.WriteHarmony(StartRandom(SongLayer.Harmony), genre, chords, key)),
                new Track(SongLayer.Melody, melody),
                new Track(SongLayer.Percussion, DrumWriter.WritePercussion(StartRandom(SongLayer.Percussion), genre, chords.Count)),
                new Track(SongLayer.Pad, ChordWriter.WritePad(StartRandom(SongLayer.Pad), genre, chords, key)),
                new Track(
                    SongLayer.CounterMelody,
                    TuneWriter.WriteCounterMelody(StartRandom(SongLayer.CounterMelody), genre, chords, melody, key)),
            ]);

        RandomStream StartRandom(SongLayer part)
        {
            return new RandomStream(seed, $"{name}/{part}");
        }
    }

    /// <summary>Writes a quiet section without drums and tunes, in which the bass plays one long note in each bar.</summary>
    public Section WriteBreak(string name, IReadOnlyList<int> chords)
    {
        Section section = Write(name, chords);
        return section with { Tracks = [.. section.Tracks.Select(MakeQuiet)] };
    }

    private static Track MakeQuiet(Track track)
    {
        IEnumerable<Note> notes = track.Role switch
        {
            SongLayer.Drums or SongLayer.Melody or SongLayer.CounterMelody => [],
            SongLayer.Bass => track.Notes
                .Where(note => note.Start % MusicTime.TicksPerBar == 0)
                .Select(note => note with { Length = NoteTimes.GetLength(MusicTime.StepsPerBar) }),
            _ => track.Notes,
        };
        return track with { Notes = [.. notes.Select(note => note with { Velocity = note.Velocity * 3 / 4 })] };
    }

    /// <summary>Writes one bar that leads home, and then holds the first chord of the key.</summary>
    public Section WriteOutro(string name)
    {
        Section lead = Write(name, [key.Mode == Mode.Major ? 4 : 6]);
        return lead with
        {
            Bars = 2,
            Chords = [lead.Chords[0], 0],
            Tracks = [.. lead.Tracks.Select(track => track with { Notes = [.. track.Notes, .. WriteLastBar(track.Role)] })],
        };
    }

    private IReadOnlyList<Note> WriteLastBar(SongLayer part)
    {
        return part switch
        {
            SongLayer.Drums =>
            [
                NoteTimes.Hit(bar: 1, step: 0, DrumWriter.BassDrum, velocity: 115),
                NoteTimes.Hit(bar: 1, step: 0, DrumWriter.OpenHat, velocity: 80),
            ],
            SongLayer.Bass => [Hold(ChordWriter.BassOctave, 0, velocity: 100)],
            SongLayer.Harmony => HoldChord(ChordWriter.HarmonyOctave, velocity: 70),
            SongLayer.Melody => [Hold(TuneWriter.MelodyOctave, 0, velocity: 100)],
            SongLayer.Pad => HoldChord(ChordWriter.PadOctave, velocity: 62),
            _ => [],
        };
    }

    private IReadOnlyList<Note> HoldChord(int octavePitch, int velocity)
    {
        return [Hold(octavePitch, 0, velocity), Hold(octavePitch, 2, velocity), Hold(octavePitch, 4, velocity)];
    }

    /// <summary>Makes a note that lasts for three of the four beats of the last bar.</summary>
    private Note Hold(int octavePitch, int degree, int velocity)
    {
        return new Note(
            MusicTime.TicksPerBar,
            MusicTime.TicksPerBar - MusicTime.TicksPerBeat,
            key.GetPitch(octavePitch, degree),
            velocity);
    }
}
