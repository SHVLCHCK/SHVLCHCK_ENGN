// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Leaves the low, the middle or the high tones of a sound. It can move to other tones while it runs without a click.</summary>
internal struct ToneFilter
{
    /// <summary>With this sharpness, the tones that stay are all equally loud.</summary>
    public const float Even = 0.7071f;

    private const float HighestHertz = 20_000f;
    private const float Silence = 1e-12f;

    private float damping;
    private float first;
    private float second;
    private float third;
    private float bandMemory;
    private float lowMemory;

    /// <param name="hertz">The tone at the edge or in the middle.</param>
    /// <param name="sharpness">How narrow it is around that tone.</param>
    public void Set(float hertz, float sharpness)
    {
        float turn = MathF.Tan(MathF.PI * Math.Clamp(hertz, 5f, HighestHertz) / SoundMixer.SamplesPerSecond);
        damping = 1f / sharpness;
        first = 1f / (1f + (turn * (turn + damping)));
        second = turn * first;
        third = turn * second;
    }

    /// <summary>Uses the same numbers as another one, but keeps what this one remembers.</summary>
    public void SetLike(in ToneFilter other)
    {
        damping = other.damping;
        first = other.first;
        second = other.second;
        third = other.third;
    }

    public void Clear()
    {
        bandMemory = 0f;
        lowMemory = 0f;
    }

    /// <summary>Forgets what is far too soft to be heard. Processors are very slow with numbers that small.</summary>
    public void Settle()
    {
        if (MathF.Abs(bandMemory) < Silence && MathF.Abs(lowMemory) < Silence)
        {
            Clear();
        }
    }

    public float TakeLow(float sample)
    {
        return MoveOn(sample).Low;
    }

    /// <summary>The tone in the middle stays as loud as it was.</summary>
    public float TakeBand(float sample)
    {
        return MoveOn(sample).Band * damping;
    }

    public float TakeHigh(float sample)
    {
        (float band, float low) = MoveOn(sample);
        return sample - (damping * band) - low;
    }

    private (float Band, float Low) MoveOn(float sample)
    {
        float rest = sample - lowMemory;
        float band = (first * bandMemory) + (second * rest);
        float low = lowMemory + (second * bandMemory) + (third * rest);
        bandMemory = (2f * band) - bandMemory;
        lowMemory = (2f * low) - lowMemory;
        return (band, low);
    }
}
