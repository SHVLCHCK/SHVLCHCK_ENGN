// 270101_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Voices.Tests;

/// <summary>Every sample is the one that the voice editor makes.</summary>
public sealed class SamplesLikeTheEditorTests
{
    private const string Line = "Hello there. Do you want to hear a story?";

    /// <summary>The numbers that the reference voice was changed with.</summary>
    private static readonly Feeling Sad = new() { Pitch = 0.9f, Speed = 0.8f, Breath = 0.2f };

    [Theory]
    [InlineData("")]
    [InlineData("other")]
    public void AllLinesOfAllVoicesSoundAsInTheEditor(string folder)
    {
        VoiceBank bank = ReferenceVoices.Load(folder);
        string[] references = File.ReadAllLines(Path.Combine(ReferenceVoices.Folder, folder, "samples.txt"));
        Assert.Equal(bank.VoiceNames.Count * 10, references.Length);

        Assert.All(references, reference =>
        {
            string[] values = reference.Split('\t');
            string text = values[1].Replace("\\t", "\t", StringComparison.Ordinal).Replace("\\n", "\n", StringComparison.Ordinal);
            float[] samples = ReferenceVoices.Render(bank, values[0], text);
            SampleSummary.Parse(values[2], values[3], values[4]).AssertIsEqual(samples, $"\"{text}\" of {values[0]}");
        });
    }

    [Fact]
    public void AFeelingChangesTheSameNumbersAsTheEditorWould()
    {
        VoiceBank bank = ReferenceVoices.Load();

        float[] changed = ReferenceVoices.Render(bank, ReferenceVoices.Words, Line, Sad);

        Assert.Equal(ReferenceVoices.Render(bank, ReferenceVoices.SadWords, Line), changed);
        Assert.NotEqual(ReferenceVoices.Render(bank, ReferenceVoices.Words, Line), changed);
    }

    [Theory]
    [InlineData(ReferenceVoices.Words)]
    [InlineData(ReferenceVoices.Murmur)]
    public void TheSizeOfThePiecesDoesNotMatter(string voice)
    {
        VoiceBank bank = ReferenceVoices.Load();

        Assert.Equal(
            ReferenceVoices.Render(bank, voice, Line, pieceLength: 1),
            ReferenceVoices.Render(bank, voice, Line, pieceLength: 5000));
    }

    [Fact]
    public void AFeelingWithoutNumbersChangesNothing()
    {
        VoiceBank bank = ReferenceVoices.Load();

        Assert.Equal(
            ReferenceVoices.Render(bank, ReferenceVoices.Words, Line),
            ReferenceVoices.Render(bank, ReferenceVoices.Words, Line, new Feeling()));
    }

    [Fact]
    public void AFeelingCanBeQuieterAndIsNeverTooLoud()
    {
        VoiceBank bank = ReferenceVoices.Load();
        float usual = GetPeak(bank, feeling: null);

        Assert.Equal(usual / 2, GetPeak(bank, new Feeling { Volume = 0.5f }), tolerance: 0.001f);
        Assert.InRange(GetPeak(bank, new Feeling { Volume = 2f }), usual, 1f);
    }

    [Fact]
    public void AVoiceWithWordsCanMurmurInstead()
    {
        VoiceBank bank = ReferenceVoices.Load();

        float[] murmur = ReferenceVoices.Render(bank, ReferenceVoices.Words, "Hm. Hm", mode: VoiceMode.OnlyMurmurs);

        // Four letters of 0.09 seconds, a space of 0.12 and a full stop of 0.3.
        Assert.Equal((4 * 1985) + 2646 + 6615, murmur.Length);
    }

    private static float GetPeak(VoiceBank bank, Feeling? feeling)
    {
        return ReferenceVoices.Render(bank, ReferenceVoices.Words, Line, feeling).Max(MathF.Abs);
    }
}
