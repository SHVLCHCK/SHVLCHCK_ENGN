// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Music.Notes;

namespace Shvlchck.Composing.Writing;

/// <summary>What the composer chooses from. The patterns were written by a person, and the seed picks and varies them.</summary>
/// <remarks>
/// Changing a genre's file changes every song that is composed for it from then on. Songs that were saved keep their notes.
/// </remarks>
/// <param name="Name">The name that people read. Project files have it.</param>
/// <param name="TempoMin">The slowest tempo, in beats per minute.</param>
/// <param name="TempoSteps">How many tempos there are. Each is 4 beats per minute faster than the one before it.</param>
/// <param name="Modes">The scales.</param>
/// <param name="Progressions">
/// The chords for each scale. Each entry has two halves of four bars, and a chord is the place of its first note in the scale.
/// </param>
/// <param name="Kicks">Patterns for the bass drum, as steps in a bar.</param>
/// <param name="Snares">The steps of the snare drum.</param>
/// <param name="HatChance">How likely the first of the two distances between hats is, in percent.</param>
/// <param name="HatEvery">The two distances between hats, in steps. 0 is for no hats.</param>
/// <param name="Fill">Whether every fourth bar ends with a few fast hits of the snare drum.</param>
/// <param name="Toms">Patterns for the toms, as steps in a bar.</param>
/// <param name="Shaker">Whether the percussion has a shaker.</param>
/// <param name="Bass">Patterns for the bass, with one note at each place.</param>
/// <param name="Arpeggios">Orders in which the harmony plays the notes of a chord one by one.</param>
/// <param name="Chords">Patterns for the harmony, with whole chords. They are used when there are no arpeggios.</param>
/// <param name="Rhythms">Rhythms for the melody.</param>
/// <param name="BassProgram">The bass of a SoundFont, as the number of a MIDI program.</param>
/// <param name="HarmonyProgram">The harmony of a SoundFont.</param>
/// <param name="MelodyProgram">The melody of a SoundFont.</param>
/// <param name="PadVoicings">The chords that the pad can hold, as places in the scale above the first note of the chord.</param>
/// <param name="PadHold">How many bars the pad holds a chord that comes again.</param>
/// <param name="PadProgram">The pad of a SoundFont.</param>
/// <param name="CounterRhythms">Rhythms for the counter-melody.</param>
/// <param name="CounterProgram">The counter-melody of a SoundFont.</param>
internal sealed record Genre(
    string Name,
    int TempoMin,
    int TempoSteps,
    IReadOnlyList<Mode> Modes,
    IReadOnlyDictionary<Mode, int[][][]> Progressions,
    IReadOnlyList<int[]> Kicks,
    int[] Snares,
    int HatChance,
    int[] HatEvery,
    bool Fill,
    IReadOnlyList<int[]> Toms,
    bool Shaker,
    IReadOnlyList<PatternHit[]> Bass,
    IReadOnlyList<int[]> Arpeggios,
    IReadOnlyList<PatternHit[]> Chords,
    IReadOnlyList<PatternHit[]> Rhythms,
    int BassProgram,
    int HarmonyProgram,
    int MelodyProgram,
    IReadOnlyList<int[]> PadVoicings,
    int PadHold,
    int PadProgram,
    IReadOnlyList<PatternHit[]> CounterRhythms,
    int CounterProgram)
{
    private static readonly string[] FileNames =
        ["adventure", "classical", "rock", "pop", "ambient", "horror", "synthwave", "orchestral"];

    private static readonly Lazy<IReadOnlyList<Genre>> Genres =
        new(() => [.. FileNames.Select(name => EmbeddedJson.Read($"Genres.{name}", ComposingJson.Default.Genre))]);

    public static IReadOnlyList<Genre> All => Genres.Value;

    /// <exception cref="ShvlchckException">Thrown when there is no such genre. The message lists all of them.</exception>
    public static Genre Find(string name)
    {
        return All.FirstOrDefault(genre => genre.Name == name)
            ?? throw UnknownName.CreateError("genre", name, All.Select(genre => genre.Name));
    }

    public static Genre FindOrFirst(string name)
    {
        return All.FirstOrDefault(genre => genre.Name == name) ?? All[0];
    }
}
