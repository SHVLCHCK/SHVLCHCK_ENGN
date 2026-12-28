// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Voices.Files;

/// <summary>A file of the voice editor, exactly as it was saved.</summary>
internal sealed record VoicesFile
{
    /// <summary>The version of the files that the editor saves.</summary>
    public const int Version = 1;

    public static DataFormat<VoicesFile> Format { get; } =
        new("voices", Version, "The voices of the voice editor.", VoicesFileJson.Default.VoicesFile)
        {
            Origin = new DataFileOrigin(
                "version",
                "The voice editor never saved such a file. Open the voices in it and export them again.",
                "The file was saved by a newer version of the voice editor than this engine knows, so update the engine.")
            {
                IsOtherProgram = true,
                AllowsUnknownValues = true,
            },
        };

    [DataValue("How many samples a second has.", Minimum = 8000, Maximum = 48_000)]
    public required int SampleRate { get; init; }

    [DataValue("How loud all voices are.", Minimum = 0, Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("The voices.")]
    public required IReadOnlyList<VoicesFileVoice> Voices { get; init; }

    [DataValue(
        "The words with their sounds.",
        Pattern = "(?i:" + PronunciationsFile.SoundsPattern + ")",
        PatternMeaning = PronunciationsFile.SoundsMeaning)]
    public IReadOnlyDictionary<string, string>? Pronunciations { get; init; }
}

/// <summary>One voice.</summary>
internal sealed record VoicesFileVoice
{
    [DataValue("What the voice is called.", Pattern = @"\S", PatternMeaning = "a name with at least one letter")]
    public required string Name { get; init; }

    [DataValue("Whether the voice murmurs (babble) or says words (formant).")]
    public required VoiceEngine Engine { get; init; }

    [DataValue("Makes two voices with the same numbers sound different.")]
    public required int Seed { get; init; }

    [DataValue("How high the voice is.")]
    public required VoicesFilePitch Pitch { get; init; }

    [DataValue("How fast the voice is.")]
    public required VoicesFileTiming Timing { get; init; }

    [DataValue("How the voice sounds.")]
    public required VoicesFileTone Tone { get; init; }

    [DataValue("The melody of a sentence.")]
    public required VoicesFileProsody Prosody { get; init; }

    [DataValue("A line for trying the voice in the editor.")]
    public string? Preview { get; init; }
}

/// <summary>How high a voice is.</summary>
internal sealed record VoicesFilePitch(
    [property: DataValue("The middle pitch, in hertz.", Minimum = 40, Maximum = 2000)] float Hertz,
    [property: DataValue("How far the pitch moves from one sound to another.", Minimum = 0, Maximum = 1)] float Variance,
    [property: DataValue("How far the pitch bends within a sound.", Minimum = 0, Maximum = 1)] float Glide);

/// <summary>How fast a voice is, in seconds.</summary>
internal sealed record VoicesFileTiming(
    [property: DataValue("The length of a sound, in seconds.", Minimum = 0.02, Maximum = 1)] float Syllable,
    [property: DataValue("The pause between two words, in seconds.", Minimum = 0, Maximum = 2)] float WordGap,
    [property: DataValue("The pause after a sentence, in seconds.", Minimum = 0, Maximum = 2)] float SentenceGap);

/// <summary>How a voice sounds.</summary>
internal sealed record VoicesFileTone(
    [property: DataValue("The shape of the wave.")] VoiceWaveform Waveform,
    [property: DataValue("How clear the vowels are when it murmurs.", Minimum = 0, Maximum = 1)] float VowelStrength,
    [property: DataValue("How much breath is heard.", Minimum = 0, Maximum = 1)] float Breath,
    [property: DataValue("The size of the throat. A higher number is a smaller person.", Minimum = 0.5, Maximum = 2)] float FormantScale,
    [property: DataValue("How uneven the voice is.", Minimum = 0, Maximum = 0.05)] float Jitter,
    [property: DataValue("How loud the voice is.", Minimum = 0, Maximum = 1)] float Volume,
    [property: DataValue("How sharp sounds such as s are.", Minimum = 0, Maximum = 1)] float ConsonantHiss = 1);

/// <summary>The melody of a sentence.</summary>
internal sealed record VoicesFileProsody(
    [property: DataValue("How far the pitch falls through a sentence.", Minimum = 0, Maximum = 0.6)] float Declination,
    [property: DataValue("How much higher a strong syllable is.", Minimum = 0, Maximum = 0.5)] float Accent);

/// <summary>What kind of voice it is, with the names of the editor.</summary>
[JsonConverter(typeof(DataEnumConverter<VoiceEngine>))]
internal enum VoiceEngine
{
    /// <summary>It murmurs: every letter is a short sound.</summary>
    Babble,

    /// <summary>It says real words.</summary>
    Formant,
}

/// <summary>The shape of the wave that a murmuring voice begins with.</summary>
[JsonConverter(typeof(DataEnumConverter<VoiceWaveform>))]
internal enum VoiceWaveform
{
    Sine,
    Triangle,
    Square,
    Sawtooth,
}

/// <summary>The code that .NET generates to read the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(VoicesFile))]
internal sealed partial class VoicesFileJson : JsonSerializerContext;
