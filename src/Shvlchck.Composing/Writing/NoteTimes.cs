// 261230_code
// 261230_documentation
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>Turns bars and steps into the ticks of notes.</summary>
internal static class NoteTimes
{
    /// <summary>Notes end a little before the next one starts.</summary>
    private const int GapBetweenNotes = MusicTime.TicksPerStep / 4;

    /// <summary>The length of a drum hit. The drums ring for as long as they need, whatever it is.</summary>
    private const int DrumLength = MusicTime.TicksPerStep / 2;

    public static int GetStart(int bar, int step)
    {
        return (bar * MusicTime.TicksPerBar) + (step * MusicTime.TicksPerStep);
    }

    /// <summary>Gives the length of a note that fills some steps.</summary>
    public static int GetLength(int stepCount)
    {
        return (stepCount * MusicTime.TicksPerStep) - GapBetweenNotes;
    }

    public static Note Hit(int bar, int step, int drum, int velocity)
    {
        return new Note(GetStart(bar, step), DrumLength, drum, velocity);
    }

    public static IReadOnlyList<Note> Sort(IEnumerable<Note> notes)
    {
        return [.. notes.OrderBy(note => note.Start).ThenBy(note => note.Pitch)];
    }
}
