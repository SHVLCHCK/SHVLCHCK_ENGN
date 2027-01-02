// 261230_code
// 261230_documentation
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>The key of a song. The parts ask it for their notes.</summary>
/// <param name="Tonic">The first note of the key, from 0 for C to 11 for B.</param>
/// <param name="Mode">The scale.</param>
internal readonly record struct ScoreKey(int Tonic, Mode Mode)
{
    private const int SemitonesPerOctave = 12;
    private const int NotesPerOctave = 7;

    /// <summary>A chord is every second note of the scale, three times.</summary>
    private static readonly int[] ChordDegrees = [0, 2, 4];

    /// <summary>Gives the pitch of a place in the scale.</summary>
    /// <param name="octavePitch">The C from which the part counts, such as 60 for the one in the middle.</param>
    /// <param name="degree">The place in the scale, where 0 is the first note of the key.</param>
    public int GetPitch(int octavePitch, int degree)
    {
        return Scales.GetPitch(octavePitch + Tonic, Mode, degree);
    }

    public bool HasPitch(int pitch)
    {
        return Scales.GetNextPitch(pitch - 1, Tonic, Mode) == pitch;
    }

    /// <summary>Whether a pitch is one of the three notes of a chord, in any octave.</summary>
    public bool IsInChord(int pitch, int chord)
    {
        foreach (int degree in ChordDegrees)
        {
            if (GetPitch(0, chord + degree) % SemitonesPerOctave == pitch % SemitonesPerOctave)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the place in the scale that is closest to another one and belongs to a chord.</summary>
    public static int FindChordDegree(int degree, int chord)
    {
        // Two notes of a chord are never further apart than four places, so one is always this close.
        const int MostDistance = 3;

        for (int distance = 0; distance <= MostDistance; distance++)
        {
            if (IsChordDegree(degree - distance, chord))
            {
                return degree - distance;
            }

            if (IsChordDegree(degree + distance, chord))
            {
                return degree + distance;
            }
        }

        return chord;
    }

    private static bool IsChordDegree(int degree, int chord)
    {
        int placeInChord = (((degree - chord) % NotesPerOctave) + NotesPerOctave) % NotesPerOctave;
        return ChordDegrees.Contains(placeInChord);
    }
}
