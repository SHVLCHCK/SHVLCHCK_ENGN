// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Music.Files;
using Shvlchck.Music.Notes;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing.Files;

/// <summary>A project file as it is written. The order of the values is that of the Soundtrack Editor, so that both write the same file.</summary>
/// <remarks>
/// <see cref="SongFile"/> of the music library is how files are read. It cannot be used to write them, because there the values that
/// older files can lack come last.
/// </remarks>
internal sealed record SavedFile(int SchemaVersion, SavedProject Project);

/// <summary>The song with its settings.</summary>
internal sealed record SavedProject(
    SavedScore Song,
    int Tempo,
    int Octave,
    string Style,
    Mixer Mix,
    string? SoundFont,
    Mood Mood,
    Remix Remix,
    SongFileLocks Locks,
    string Name,
    string Description,
    string Author,
    string Version,
    string Notes,
    string Notices,
    string Website,
    SavedInstruments Instruments,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SavedSnapshot? Snapshot,
    IReadOnlyList<StateSettings> States,
    LayerThresholds Layers,
    IReadOnlyDictionary<string, SongFileStinger> StingerDefinitions);

/// <summary>The notes.</summary>
internal sealed record SavedScore(
    ulong Seed,
    int GeneratorVersion,
    int Tonic,
    Mode Mode,
    int Bpm,
    Section Intro,
    Section A,
    Section B,
    Section C,
    Section Break,
    Section Outro,
    string Genre);

/// <summary>The sounds of the parts, and which recorded instruments play them.</summary>
internal sealed record SavedInstruments(
    DrumKit DrumKit,
    SynthVoice Bass,
    SynthVoice Harmony,
    SynthVoice Melody,
    SynthVoice Pad,
    SynthVoice CounterMelody,
    bool Sampled,
    int BassProgram,
    int HarmonyProgram,
    int MelodyProgram,
    int PadProgram,
    int CounterProgram);

/// <summary>The song with its mood and remix. It has no notes when only the tempo or the frequencies change.</summary>
internal sealed record SavedSnapshot(int ArrangerVersion, string Fingerprint, double TempoScale, float Cutoff, SavedScore? Song);

/// <summary>The code that .NET generates to write projects.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, WriteIndented = true)]
[JsonSerializable(typeof(SavedFile))]
internal sealed partial class SavedProjectJson : JsonSerializerContext;
