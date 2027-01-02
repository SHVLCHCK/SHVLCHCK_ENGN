// 270101_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;
using Shvlchck.Voices.Making;

namespace Shvlchck.Voices.Tests;

/// <summary>The voices that tools/Shvlchck.VoiceReferences wrote with the voice editor.</summary>
internal static class ReferenceVoices
{
    /// <summary>A voice that says words, one with the same numbers changed by a feeling, and one that murmurs.</summary>
    public const string Words = "Words";
    public const string SadWords = "Words, sad";
    public const string Murmur = "Murmur";

    public static string Folder { get; } =
        Path.Combine(SavedSchema.FindRepository(), "tests", "Shvlchck.Voices.Tests", "References");

    public static VoiceBank Load(string folder = "")
    {
        string path = Path.Combine(Folder, folder, "voices.json");
        return VoiceBank.Read(File.ReadAllBytes(path), "voices/voices.json", path);
    }

    /// <summary>Makes all samples of a line, in pieces of a size that fits to nothing.</summary>
    public static float[] Render(
        VoiceBank bank,
        string voice,
        string text,
        Feeling? feeling = null,
        VoiceMode mode = VoiceMode.WordsAndMurmurs,
        int pieceLength = 777)
    {
        SpeechLine line = new();
        bank.Prepare(line, voice, text, feeling, mode);
        List<float> samples = [];
        float[] piece = new float[pieceLength];
        int count;

        do
        {
            count = line.Read(piece);
            samples.AddRange(piece.AsSpan(0, count));
        }
        while (count == pieceLength);

        return [.. samples];
    }
}
