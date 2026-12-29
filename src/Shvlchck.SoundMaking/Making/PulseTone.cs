// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A tone made of short pulses, with many overtones, such as wings that beat or a motor that fires.</summary>
/// <remarks>
/// Each overtone is softer than the one before by the same factor. All of them together are one short formula, which costs no more than a
/// single tone. It is as loud as it is told, whatever its overtones are.
/// </remarks>
internal struct PulseTone
{
    /// <summary>Overtones up to this tone may be heard. Above it, they would come back as wrong tones.</summary>
    private const float HighestOvertone = 18_000f;

    private float phase;
    private float turn;
    private float loudness;

    /// <summary>Counts how often a new pulse began, so that each one can be a little different.</summary>
    public int Pulses { get; private set; }

    public void Clear()
    {
        this = default;
    }

    /// <summary>Adds the next block. Height and loudness glide there from the ones of the last block.</summary>
    /// <param name="samples">Gets the tone.</param>
    /// <param name="hertz">How often a pulse comes.</param>
    /// <param name="sharpness">How loud each overtone is compared to the one before, below 1.</param>
    /// <param name="newLoudness">How loud it is on average at the end of the block.</param>
    public void AddTo(Span<float> samples, float hertz, float sharpness, float newLoudness)
    {
        float wantedTurn = hertz / SoundGenerator.SamplesPerSecond;
        turn = turn == 0f ? wantedTurn : turn;
        float turnChange = (wantedTurn - turn) / samples.Length;

        // Overtones above the limit are softer than a thousandth.
        float highest = MathF.Pow(0.001f, MathF.Max(hertz, 1f) / HighestOvertone);
        float next = MathF.Min(sharpness, highest);
        float square = next * next;
        float evening = MathF.Sqrt((1f - square) / (2f * square));
        float wanted = newLoudness * evening;
        float change = (wanted - loudness) / samples.Length;

        for (int index = 0; index < samples.Length; index++)
        {
            turn += turnChange;
            loudness += change;
            phase += turn;

            if (phase >= 1f)
            {
                phase -= 1f;
                Pulses++;
            }

            float bend = 1f - (2f * next * MathF.Cos(phase * MathF.Tau)) + square;
            samples[index] += (((1f - square) / bend) - 1f) * loudness;
        }

        turn = wantedTurn;
        loudness = wanted;
    }
}
