// 261227_code
// 261227_documentation
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using SHVLCHCK.Voice.Core;
using SHVLCHCK.Voice.Export;

namespace Shvlchck.VoiceReferences;

/// <summary>Writes the voices, and a checksum of each line that each voice says.</summary>
/// <remarks>The tests of Shvlchck.Voices calculate the same numbers in SampleSummary.cs. Change both together.</remarks>
internal static class References
{
    /// <summary>Another sample rate than the usual one moves every filter.</summary>
    private const int OtherSampleRate = 32_000;

    private static readonly string[] Lines =
    [
        "Hello there. Do you want to hear a story?",
        "The well is deep, and the water knows; who are you: a friend, or a thief?",
        "Wait! \"Don't open it,\" he said... (and she didn't) - not yet!",
        "I",
        "",
        "?!",
        "7 jars, 42 bees.",
        "  Two  spaces\tand a new\nline  ",
        "It\u2019s M\u00FCller\u2019s caf\u00E9.",

        // Together, these words need every spelling rule.
        "day rain law haul car make cobra cat see tea her stone these bed night pie bird bite sit moon loud cow boil boat snow for bone "
            + "piano hot fur cute cup yes my happy gym church clock city cat ghost gem goat jump knee kite sing singer net phone pen queen "
            + "shoe rose sun think top write when wet box bubble dad off hat hill mom red van zoo",
    ];

    public static void Write(string folder)
    {
        VoiceBank bank = ReferenceVoices.Create();
        VoiceExport.WriteJson(bank, Path.Combine(folder, VoicesFile.FileName));
        File.WriteAllText(Path.Combine(folder, "samples.txt"), Summarize(bank));

        string otherFolder = Path.Combine(folder, "other");
        Directory.CreateDirectory(otherFolder);
        bank.SampleRate = OtherSampleRate;
        bank.Volume = 1;
        bank.Pronunciations.Clear();
        VoiceExport.WriteJson(bank, Path.Combine(otherFolder, VoicesFile.FileName));
        File.WriteAllText(Path.Combine(otherFolder, "samples.txt"), Summarize(bank));
    }

    private static string Summarize(VoiceBank bank)
    {
        StringBuilder summary = new();

        foreach (NamedVoice voice in bank.Voices)
        {
            foreach (string line in Lines)
            {
                short[] samples = VoiceExport.Speak(bank, voice.Profile, line);
                summary.Append(voice.Name).Append('\t').Append(Escape(line)).Append('\t').Append(SummarizeSamples(samples)).Append('\n');
            }
        }

        return summary.ToString();
    }

    private static string Escape(string line)
    {
        return line.Replace("\t", "\\t", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
    }

    private static string SummarizeSamples(short[] samples)
    {
        string checksum = Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(samples.AsSpan())))[..16];
        double loudness = Math.Sqrt(samples.Sum(sample => (double)sample * sample) / Math.Max(samples.Length, 1));
        return string.Create(CultureInfo.InvariantCulture, $"{samples.Length}\t{checksum}\t{loudness:F3}");
    }
}
