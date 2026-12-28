// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Making;

/// <summary>A filter that rings at one pitch, as a part of the throat does. Several of them make a vowel.</summary>
internal struct Resonance
{
    /// <summary>A little below half the sample rate, which is the highest pitch that the samples can hold.</summary>
    private const float HighestShare = 0.45f;

    private float gain;
    private float firstFactor;
    private float secondFactor;
    private float previous;
    private float beforePrevious;

    /// <summary>Changes the pitch, and keeps what still rings.</summary>
    /// <param name="hertz">The pitch.</param>
    /// <param name="bandwidth">How wide it is. A wider one is softer.</param>
    /// <param name="samplesPerSecond">The sample rate.</param>
    public void Tune(float hertz, float bandwidth, int samplesPerSecond)
    {
        hertz = MathF.Min(hertz, samplesPerSecond * HighestShare);
        float radius = MathF.Exp(-MathF.PI * bandwidth / samplesPerSecond);
        gain = 1 - radius;
        firstFactor = 2 * radius * MathF.Cos(2 * MathF.PI * hertz / samplesPerSecond);
        secondFactor = -radius * radius;
    }

    /// <summary>Sends a sample through.</summary>
    public float Next(float input)
    {
        float output = gain * input + firstFactor * previous + secondFactor * beforePrevious;
        beforePrevious = previous;
        previous = output;
        return output;
    }
}
