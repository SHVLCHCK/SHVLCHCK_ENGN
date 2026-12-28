// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>A line that somebody speaks. The mixer makes its samples while it is heard. It can be used again for another line.</summary>
internal sealed class SpeechLine() : LiveSound("")
{
    private const int UsualWords = 128;

    private readonly WordsRenderer wordsRenderer = new();
    private readonly MurmurRenderer murmurRenderer = new();
    private readonly ReusableList<SpokenWord> words = new(UsualWords);

    private LineRenderer? renderer;
    private int samplesPerSecond = 1;

    /// <summary>The words of the text, with the times when they begin.</summary>
    public ReadOnlySpan<SpokenWord> Words => words.Items;

    /// <summary>How long the line is, in seconds.</summary>
    public float Seconds => (float)(renderer?.Length ?? 0) / samplesPerSecond;

    internal override int SamplesPerSecond => samplesPerSecond;

    /// <summary>Begins a new line. The one before must be over.</summary>
    /// <param name="name">The name of the voice.</param>
    /// <param name="text">What it says.</param>
    /// <param name="voice">Its numbers.</param>
    /// <param name="pronunciations">The words that somebody wrote down.</param>
    /// <param name="sampleRate">How many samples a second has.</param>
    /// <param name="level">How loud the line is, from 0 to 1.</param>
    public void Prepare(
        string name, string text, in VoiceProfile voice, Pronunciations pronunciations, int sampleRate, float level)
    {
        Name = name;
        samplesPerSecond = sampleRate;
        renderer = voice.SpeaksWords ? wordsRenderer : murmurRenderer;
        renderer.Prepare(text, voice, pronunciations, sampleRate, level);
        FindWords(text);
    }

    /// <summary>Gets how open the mouth is, from 0 to 1.</summary>
    /// <param name="seconds">The moment, in seconds after the start of the line.</param>
    public float GetMouthOpenness(float seconds)
    {
        if (renderer is null)
        {
            return 0;
        }

        ReadOnlySpan<LinePart> parts = renderer.Parts;
        int position = (int)(seconds * samplesPerSecond);
        int index = FindPart(parts, position);
        return index < parts.Length ? MouthShapes.GetOpenness(parts, index, position, samplesPerSecond) : 0;
    }

    internal override int Read(Span<float> samples)
    {
        return renderer?.Read(samples) ?? 0;
    }

    /// <summary>Finds the part that is heard, or the place after the last one.</summary>
    private static int FindPart(ReadOnlySpan<LinePart> parts, int position)
    {
        int low = 0;
        int high = parts.Length;

        while (low < high)
        {
            int middle = (low + high) / 2;

            if (parts[middle].End > position)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

    /// <summary>Splits the text at its spaces, and finds the first part of each piece.</summary>
    private void FindWords(string text)
    {
        words.Clear();
        ReadOnlySpan<LinePart> parts = renderer!.Parts;
        int part = 0;
        int place = 0;

        while (place < text.Length)
        {
            if (char.IsWhiteSpace(text[place]))
            {
                place++;
                continue;
            }

            int start = place;

            while (place < text.Length && !char.IsWhiteSpace(text[place]))
            {
                place++;
            }

            while (part < parts.Length && parts[part].TextStart < start)
            {
                part++;
            }

            int firstSample = part < parts.Length ? parts[part].Start : renderer.Length;
            words.Add(new SpokenWord(start, place - start, (float)firstSample / samplesPerSecond));
        }
    }
}
