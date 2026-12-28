// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Voices.Making;
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Files;

/// <summary>Reads the file of the voice editor, and finds the mistakes that show only when several values are compared.</summary>
internal static class VoicesFileReader
{
    /// <summary>The name that the voice editor gives its files. The check command knows them by it.</summary>
    public const string FileName = "voices.json";

    /// <param name="contents">The bytes of the file.</param>
    /// <param name="displayName">The name to use in error messages.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is of another version or has mistakes. The message lists all of them.
    /// </exception>
    public static VoicesFile Read(byte[] contents, string displayName)
    {
        VoicesFile file = VoicesFile.Format.Read(contents, displayName, otherFiles: null, VoiceErrorCodes.MistakeInVoices);
        ThrowIfAny(
        [
            .. FindRepeatedNames(file.Voices, contents, displayName),
            .. FindMistakesInWords(file.Pronunciations, contents, displayName),
        ]);
        return file;
    }

    /// <summary>Finds what the pattern of a pronunciation cannot say. The words can be from either kind of file.</summary>
    public static IEnumerable<DataProblem> FindMistakesInWords(
        IReadOnlyDictionary<string, string>? pronunciations, byte[] contents, string displayName)
    {
        foreach ((string word, string sounds) in pronunciations ?? new Dictionary<string, string>())
        {
            if (Pronunciations.FindMistake(word, sounds) is string mistake)
            {
                int line = ValueFinder.FindLine(contents, $"pronunciations.{word}");
                yield return new DataProblem(displayName, line, $"'pronunciations.{word}' {mistake}");
            }
        }
    }

    public static void ThrowIfAny(IReadOnlyList<DataProblem> problems)
    {
        if (problems.Count > 0)
        {
            throw new ShvlchckException(VoiceErrorCodes.MistakeInVoices, problems);
        }
    }

    public static VoiceProfile CreateProfile(VoicesFileVoice voice)
    {
        return new VoiceProfile
        {
            SpeaksWords = voice.Engine == VoiceEngine.Formant,
            Seed = voice.Seed,
            PitchHertz = voice.Pitch.Hertz,
            PitchVariance = voice.Pitch.Variance,
            Glide = voice.Pitch.Glide,
            SoundSeconds = voice.Timing.Syllable,
            WordGapSeconds = voice.Timing.WordGap,
            SentenceGapSeconds = voice.Timing.SentenceGap,
            Waveform = voice.Tone.Waveform,
            VowelStrength = voice.Tone.VowelStrength,
            Breath = voice.Tone.Breath,
            ThroatScale = voice.Tone.FormantScale,
            Jitter = voice.Tone.Jitter,
            Volume = voice.Tone.Volume,
            ConsonantHiss = voice.Tone.ConsonantHiss,
            Declination = voice.Prosody.Declination,
            Accent = voice.Prosody.Accent,
        };
    }

    private static IEnumerable<DataProblem> FindRepeatedNames(
        IReadOnlyList<VoicesFileVoice> voices, byte[] contents, string displayName)
    {
        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < voices.Count; index++)
        {
            if (!names.Add(voices[index].Name))
            {
                string path = $"voices[{index}].name";
                yield return new DataProblem(
                    displayName,
                    ValueFinder.FindLine(contents, path),
                    $"'{path}' is \"{voices[index].Name}\", which another voice is called already. Give each voice its own name.");
            }
        }
    }
}
