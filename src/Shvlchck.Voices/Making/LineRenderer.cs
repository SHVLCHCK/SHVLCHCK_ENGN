// 261227_code
// 261227_documentation
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>Turns a text into parts, whose lengths are known at once, and later into samples, a few at a time.</summary>
/// <remarks>
/// The first is done when a line starts. The second happens on the thread of the sound device, while the line is heard.
/// </remarks>
internal abstract class LineRenderer
{
    /// <summary>A line of this length needs no more room than was reserved.</summary>
    protected const int UsualCharacters = 512;

    /// <summary>A character makes at most two parts, and those of real words as many as their letters allow.</summary>
    protected const int UsualParts = (2 * UsualCharacters) + 2;

    private const float ScaleToFloat = 1f / 32_768f;

    private readonly ReusableList<LinePart> parts = new(UsualParts);

    /// <summary>The samples are rounded to 16 bits, as those of the voice editor.</summary>
    private readonly short[] rounded = new short[512];

    private int partIndex;
    private int position;
    private int fadeLength;

    public ReadOnlySpan<LinePart> Parts => parts.Items;

    /// <summary>How many samples the line has.</summary>
    public int Length { get; private set; }

    protected VoiceProfile Voice { get; private set; }

    protected int SamplesPerSecond { get; private set; }

    /// <summary>How loud the line is, from 0 to 1.</summary>
    protected float Level { get; private set; }

    /// <summary>How long the end of a line takes to get silent.</summary>
    protected abstract float FadeSeconds { get; }

    /// <summary>Begins a new line. It makes no samples yet.</summary>
    public void Prepare(ReadOnlySpan<char> text, in VoiceProfile voice, Pronunciations pronunciations, int samplesPerSecond, float level)
    {
        Voice = voice;
        SamplesPerSecond = samplesPerSecond;
        Level = level;
        Length = 0;
        partIndex = 0;
        position = 0;
        parts.Clear();
        AddParts(text, pronunciations);
        fadeLength = Math.Min(Length, (int)(samplesPerSecond * FadeSeconds));
        StartNextPart();
    }

    /// <summary>Makes the next samples.</summary>
    /// <returns>How many there are. Fewer than asked for means that the line is over.</returns>
    public int Read(Span<float> samples)
    {
        int count = 0;

        while (count < samples.Length && partIndex < parts.Count)
        {
            LinePart part = parts[partIndex];
            int length = Math.Min(Math.Min(samples.Length - count, part.End - position), rounded.Length);
            Span<short> made = rounded.AsSpan(0, length);
            RenderPart(partIndex, position - part.Start, position, made);
            FadeOut(made);
            Convert(made, samples[count..]);
            count += length;
            position += length;

            if (position == part.End)
            {
                partIndex++;
                StartNextPart();
            }
        }

        return count;
    }

    protected abstract void AddParts(ReadOnlySpan<char> text, Pronunciations pronunciations);

    /// <summary>Prepares the sound of a part.</summary>
    protected abstract void StartPart(int index, int length);

    /// <summary>Makes some samples of a part.</summary>
    /// <param name="index">Which part.</param>
    /// <param name="partOffset">How many of its samples were made before.</param>
    /// <param name="lineOffset">How many samples of the line were made before.</param>
    /// <param name="samples">Gets the samples.</param>
    protected abstract void RenderPart(int index, int partOffset, int lineOffset, Span<short> samples);

    protected void AddPart(int textStart, float seconds, float openness)
    {
        int length = (int)MathF.Round(SamplesPerSecond * seconds);
        parts.Add(new LinePart(textStart, Length, length, openness));
        Length += length;
    }

    /// <summary>Starts the next part. Those without a length are over at once.</summary>
    private void StartNextPart()
    {
        for (; partIndex < parts.Count; partIndex++)
        {
            int length = parts[partIndex].Length;
            StartPart(partIndex, length);

            if (length > 0)
            {
                return;
            }
        }
    }

    private void FadeOut(Span<short> samples)
    {
        int fadeStart = Length - fadeLength;

        for (int index = Math.Max(fadeStart - position, 0); index < samples.Length; index++)
        {
            int faded = position + index - fadeStart;
            samples[index] = (short)(samples[index] * ((fadeLength - faded - 1f) / fadeLength));
        }
    }

    private static void Convert(ReadOnlySpan<short> from, Span<float> to)
    {
        for (int index = 0; index < from.Length; index++)
        {
            to[index] = from[index] * ScaleToFloat;
        }
    }
}
